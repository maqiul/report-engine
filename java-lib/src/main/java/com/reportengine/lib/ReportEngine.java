package com.reportengine.lib;

import com.reportengine.lib.exporter.ExcelExporter;
import com.reportengine.lib.exporter.PdfExporter;
import com.reportengine.lib.model.BatchRenderRequest;
import com.reportengine.lib.model.BatchRenderResponse;
import com.reportengine.lib.model.RenderRequest;
import com.reportengine.lib.model.RenderResponse;
import com.reportengine.lib.renderer.ReportRenderer;

import java.util.List;

/**
 * ReportEngine 门面（统一入口）
 *
 * 把渲染器 + 两个导出器装到一个 Bean 里，外部调用方只需要：
 * <pre>{@code
 *   @Autowired
 *   ReportEngine engine;
 *
 *   RenderResponse resp = engine.render(request);
 *   byte[] pdf = engine.exportPdf(request);
 *   byte[] excel = engine.exportExcel(request);
 * }</pre>
 *
 * 线程安全。所有内部组件都是无状态 Bean。
 *
 * @since 0.3.0
 */
public class ReportEngine {

    private final ReportRenderer renderer;
    private final PdfExporter pdfExporter;
    private final ExcelExporter excelExporter;

    public ReportEngine() {
        this(new ReportRenderer(), new PdfExporter(), new ExcelExporter());
    }

    public ReportEngine(ReportRenderer renderer, PdfExporter pdfExporter, ExcelExporter excelExporter) {
        this.renderer = renderer;
        this.pdfExporter = pdfExporter;
        this.excelExporter = excelExporter;
    }

    /**
     * 渲染模板为中间结构（RenderResponse），可序列化为 JSON 给前端预览。
     */
    public RenderResponse render(RenderRequest request) {
        return renderer.render(request);
    }

    /**
     * 直接渲染并导出为 PDF。
     */
    public byte[] exportPdf(RenderRequest request) throws Exception {
        return pdfExporter.export(request);
    }

    /**
     * 直接渲染并导出为 Excel (.xlsx)。
     */
    public byte[] exportExcel(RenderRequest request) throws Exception {
        return excelExporter.export(request);
    }

    /**
     * 批量预览渲染（mail-merge 语义）：同一模板，batchData 每份数据渲染为一个独立文档。
     * 空 batchData 抛 IllegalArgumentException。
     *
     * @since 0.8.0
     */
    public BatchRenderResponse renderBatch(BatchRenderRequest request) {
        BatchRenderResponse response = new BatchRenderResponse();
        response.setSuccess(true);
        response.setDocuments(renderer.renderBatch(request.getTemplateJson(), request.getBatchData()));
        return response;
    }

    /**
     * 批量导出 PDF：每份数据独立渲染为一个文档，多个文档顺序拼成一份 PDF。
     * 空 batchData 抛 IllegalArgumentException。
     *
     * @since 0.8.0
     */
    public byte[] exportPdfBatch(BatchRenderRequest request) throws Exception {
        List<RenderResponse> documents = renderer.renderBatch(request.getTemplateJson(), request.getBatchData());
        return pdfExporter.exportBatch(request.getTemplateJson(), documents);
    }

    /**
     * 批量导出 Excel：每份文档独立 sheet（Doc 1 / Doc 2 / ...）合入同一个工作簿。
     * 空 batchData 抛 IllegalArgumentException。
     *
     * @since 0.8.0
     */
    public byte[] exportExcelBatch(BatchRenderRequest request) throws Exception {
        return excelExporter.exportBatch(request.getTemplateJson(), request.getBatchData());
    }
}