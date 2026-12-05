package com.reportengine.lib;

import com.fasterxml.jackson.databind.ObjectMapper;
import com.itextpdf.kernel.pdf.PdfDocument;
import com.itextpdf.kernel.pdf.PdfReader;
import com.reportengine.lib.exporter.ExcelExporter;
import com.reportengine.lib.exporter.PdfExporter;
import com.reportengine.lib.model.BatchRenderRequest;
import com.reportengine.lib.model.BatchRenderResponse;
import com.reportengine.lib.model.RenderResponse;
import com.reportengine.lib.renderer.ReportRenderer;
import org.apache.poi.ss.usermodel.CellType;
import org.apache.poi.xssf.usermodel.XSSFRow;
import org.apache.poi.xssf.usermodel.XSSFSheet;
import org.apache.poi.xssf.usermodel.XSSFWorkbook;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.DisplayName;
import org.junit.jupiter.api.Test;

import java.io.ByteArrayInputStream;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.HashMap;
import java.util.List;
import java.util.Map;

import static org.junit.jupiter.api.Assertions.*;
import static org.assertj.core.api.Assertions.assertThat;

/**
 * 批量预览/批量导出（mail-merge 语义）测试：
 *   - ReportRenderer.renderBatch：每份数据一个独立文档，数据互不串
 *   - PdfExporter.exportBatch：多文档顺序拼成一份 PDF
 *   - ExcelExporter.exportBatch：每文档独立 sheet（Doc N）
 * 注意：Java 端为流式布局（每份文档一页），不断言 .NET 式分页页数。
 */
class BatchRenderTest {

    /** detail band 每行输出 {{currentRow.name}}，另有页脚页码变量 */
    private static final String TEMPLATE = "{\n" +
        "  \"page\":{\"width\":210,\"height\":297},\n" +
        "  \"bands\":[" +
        "    {\"type\":\"detail\",\"height\":10,\"dataSource\":\"ds\",\"elements\":[" +
        "      {\"type\":\"text\",\"x\":10,\"y\":0,\"width\":80,\"height\":8,\"text\":\"{{currentRow.name}}\"}" +
        "    ]}," +
        "    {\"type\":\"pageFooter\",\"height\":10,\"elements\":[" +
        "      {\"type\":\"text\",\"x\":0,\"y\":0,\"width\":210,\"height\":8,\"text\":\"第 {{page}} / {{totalPages}} 页\",\"alignment\":\"center\"}" +
        "    ]}" +
        "  ]}";

    private ReportRenderer renderer;
    private ReportEngine engine;

    @BeforeEach
    void setUp() {
        renderer = new ReportRenderer();
        engine = new ReportEngine();
    }

    private static Map<String, List<Map<String, Object>>> payload(String... names) {
        Map<String, List<Map<String, Object>>> ds = new HashMap<>();
        List<Map<String, Object>> rows = new ArrayList<>();
        for (String n : names) {
            rows.add(Map.of("name", n));
        }
        ds.put("ds", rows);
        return ds;
    }

    private static List<String> textsOf(RenderResponse response) {
        List<String> texts = new ArrayList<>();
        for (RenderResponse.PageInfo page : response.getPages()) {
            for (RenderResponse.RenderedElementInfo el : page.getElements()) {
                if (el.getText() != null) texts.add(el.getText());
            }
        }
        return texts;
    }

    // ==================== 渲染层批量 ====================

    @Test
    @DisplayName("renderBatch：2 份数据应产出 2 个独立文档")
    void renderBatchTwoPayloadsProduceIndependentDocuments() {
        List<RenderResponse> docs = renderer.renderBatch(TEMPLATE, List.of(
            payload("A1", "A2", "A3"),
            payload("B1")
        ));

        assertEquals(2, docs.size());
        for (RenderResponse doc : docs) {
            assertTrue(doc.isSuccess());
            // Java 流式布局：每份文档一个页面条目
            assertEquals(1, doc.getPages().size());
        }
    }

    @Test
    @DisplayName("renderBatch：各文档只含自己的行数据，互不串")
    void renderBatchPayloadsNotCrossContaminated() {
        List<RenderResponse> docs = renderer.renderBatch(TEMPLATE, List.of(
            payload("Acme", "Anvil"),
            payload("Globex")
        ));

        List<String> doc1 = textsOf(docs.get(0));
        List<String> doc2 = textsOf(docs.get(1));
        assertThat(doc1).contains("Acme").contains("Anvil").doesNotContain("Globex");
        assertThat(doc2).contains("Globex").doesNotContain("Acme").doesNotContain("Anvil");
    }

    @Test
    @DisplayName("renderBatch：空 batchData 应抛 IllegalArgumentException")
    void renderBatchEmptyThrows() {
        assertThrows(IllegalArgumentException.class,
            () -> renderer.renderBatch(TEMPLATE, List.of()));
        assertThrows(IllegalArgumentException.class,
            () -> renderer.renderBatch(TEMPLATE, null));
    }

    // ==================== 门面批量预览 ====================

    @Test
    @DisplayName("engine.renderBatch：响应 documents 数与数据份数一致")
    void engineRenderBatchReturnsDocumentsPerPayload() {
        BatchRenderRequest request = new BatchRenderRequest(TEMPLATE, List.of(
            payload("A1", "A2", "A3"),
            payload("B1")
        ));
        BatchRenderResponse response = engine.renderBatch(request);

        assertTrue(response.isSuccess());
        assertEquals(2, response.getDocuments().size());
        assertEquals(2, response.getTotalDocuments());
        assertThat(textsOf(response.getDocuments().get(0))).contains("A1").doesNotContain("B1");
        assertThat(textsOf(response.getDocuments().get(1))).contains("B1").doesNotContain("A1");
    }

    // ==================== PDF 批量导出 ====================

    @Test
    @DisplayName("exportPdfBatch：2 份数据拼成一份有效 PDF（%PDF 头，每文档各占一页）")
    void exportPdfBatchProducesSingleConcatenatedPdf() throws Exception {
        List<RenderResponse> docs = renderer.renderBatch(TEMPLATE, List.of(
            payload("A1", "A2", "A3"),
            payload("B1")
        ));
        byte[] pdf = new PdfExporter().exportBatch(TEMPLATE, docs);

        assertNotNull(pdf);
        assertThat(pdf.length).isGreaterThan(0);
        assertEquals("%PDF-", new String(Arrays.copyOfRange(pdf, 0, 5)));

        try (PdfDocument doc = new PdfDocument(new PdfReader(new ByteArrayInputStream(pdf)))) {
            // Java 流式布局：每份批量文档恰好一页
            assertEquals(2, doc.getNumberOfPages());
        }
    }

    @Test
    @DisplayName("exportPdfBatch：空文档列表应抛 IllegalArgumentException")
    void exportPdfBatchEmptyThrows() {
        assertThrows(IllegalArgumentException.class,
            () -> new PdfExporter().exportBatch(TEMPLATE, List.of()));
        assertThrows(IllegalArgumentException.class,
            () -> new PdfExporter().exportBatch(TEMPLATE, null));
    }

    // ==================== Excel 批量导出 ====================

    @Test
    @DisplayName("exportExcelBatch：每文档独立 sheet（Doc 1 / Doc 2），数据互不串")
    void exportExcelBatchOneSheetPerDocument() throws Exception {
        byte[] xlsx = new ExcelExporter().exportBatch(TEMPLATE, List.of(
            payload("Acme", "Anvil"),
            payload("Globex")
        ));

        assertNotNull(xlsx);
        assertThat(xlsx.length).isGreaterThan(0);

        try (XSSFWorkbook wb = new XSSFWorkbook(new ByteArrayInputStream(xlsx))) {
            List<String> sheetNames = new ArrayList<>();
            for (int i = 0; i < wb.getNumberOfSheets(); i++) {
                sheetNames.add(wb.getSheetName(i));
            }
            assertEquals(List.of("Doc 1", "Doc 2"), sheetNames);

            List<String> doc1Texts = cellTexts(wb.getSheetAt(0));
            List<String> doc2Texts = cellTexts(wb.getSheetAt(1));
            assertThat(doc1Texts).contains("Acme").contains("Anvil").doesNotContain("Globex");
            assertThat(doc2Texts).contains("Globex").doesNotContain("Acme");
        }
    }

    @Test
    @DisplayName("exportExcelBatch：空 batchData 应抛 IllegalArgumentException")
    void exportExcelBatchEmptyThrows() {
        assertThrows(IllegalArgumentException.class,
            () -> new ExcelExporter().exportBatch(TEMPLATE, List.of()));
        assertThrows(IllegalArgumentException.class,
            () -> new ExcelExporter().exportBatch(TEMPLATE, null));
    }

    private List<String> cellTexts(XSSFSheet sheet) {
        List<String> texts = new ArrayList<>();
        for (int r = 0; r <= sheet.getLastRowNum(); r++) {
            XSSFRow row = sheet.getRow(r);
            if (row == null) continue;
            for (int c = 0; c < row.getLastCellNum(); c++) {
                if (row.getCell(c) != null && row.getCell(c).getCellType() == CellType.STRING) {
                    texts.add(row.getCell(c).getStringCellValue());
                }
            }
        }
        return texts;
    }

    // ==================== REST 契约字段名（对齐 ASP.NET camelCase） ====================

    @Test
    @DisplayName("Jackson 序列化字段名应与 .NET 契约一致：templateJson/batchData/documents/success/error")
    void jsonFieldNamesMatchDotNetContract() throws Exception {
        ObjectMapper mapper = new ObjectMapper();

        BatchRenderRequest request = mapper.readValue(
            "{\"templateJson\":\"{}\",\"batchData\":[{\"ds\":[{\"name\":\"A\"}]}]}",
            BatchRenderRequest.class);
        assertEquals("{}", request.getTemplateJson());
        assertEquals(1, request.getBatchData().size());

        BatchRenderResponse response = new BatchRenderResponse();
        response.setSuccess(true);
        response.setDocuments(List.of());
        String json = mapper.writeValueAsString(response);
        assertThat(json).contains("\"success\"").contains("\"documents\"").contains("\"totalDocuments\"");
        assertThat(json).doesNotContain("\"Documents\"");
    }
}
