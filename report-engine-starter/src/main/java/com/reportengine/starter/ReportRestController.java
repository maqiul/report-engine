package com.reportengine.starter;

import com.reportengine.lib.ReportEngine;
import com.reportengine.lib.model.BatchRenderRequest;
import com.reportengine.lib.model.BatchRenderResponse;
import com.reportengine.lib.model.RenderRequest;
import com.reportengine.lib.model.RenderResponse;
import com.reportengine.lib.store.TemplateStore;
import org.springframework.http.HttpHeaders;
import org.springframework.http.MediaType;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.*;

import java.util.ArrayList;
import java.util.Map;
import java.util.List;
import java.util.Optional;

/**
 * Starter 自动暴露的 REST 端点
 *
 * <ul>
 *   <li>POST {prefix}/render/preview         - 渲染为 JSON（前端预览）</li>
 *   <li>POST {prefix}/render/preview-batch   - 批量预览（mail-merge，每份数据一个文档）</li>
 *   <li>POST {prefix}/export/pdf             - 导出 PDF</li>
 *   <li>POST {prefix}/export/pdf/batch       - 批量导出 PDF（多文档顺序拼成一份）</li>
 *   <li>POST {prefix}/export/excel           - 导出 Excel</li>
 *   <li>POST {prefix}/export/excel/batch     - 批量导出 Excel（每文档独立 sheet）</li>
 *   <li>POST {prefix}/render-by-id/{id}      - 用 TemplateStore 加载模板 + 渲染</li>
 * </ul>
 *
 * @since 0.3.0
 */
@RestController
@RequestMapping("${report.engine.rest-prefix:/api/reports}")
public class ReportRestController {

    private final ReportEngine engine;
    private final ReportEngineProperties props;
    private final TemplateStore store;

    public ReportRestController(ReportEngine engine,
                                ReportEngineProperties props,
                                TemplateStore store) {
        this.engine = engine;
        this.props = props;
        this.store = store;
    }

    @PostMapping("/render/preview")
    public RenderResponse renderPreview(@RequestBody RenderRequest request) {
        return engine.render(request);
    }

    /**
     * 批量预览（mail-merge）：同一模板渲染多份数据，每份一个文档（页码/结构各自独立）。
     * 响应字段 success/error/documents 与 .NET WebApi BatchRenderResponse 契约一致。
     * 空 batchData 返回 success=true、documents=[]（对齐 .NET PreviewBatch 逐份循环语义）。
     */
    @PostMapping("/render/preview-batch")
    public BatchRenderResponse renderPreviewBatch(@RequestBody BatchRenderRequest request) {
        List<Map<String, List<Map<String, Object>>>> batchData =
            request.getBatchData() != null ? request.getBatchData() : List.of();

        List<RenderResponse> documents = new ArrayList<>();
        for (Map<String, List<Map<String, Object>>> data : batchData) {
            RenderResponse doc = engine.render(new RenderRequest(request.getTemplateJson(), data));
            if (!doc.isSuccess()) {
                // 对齐 .NET：渲染失败整体返回 success=false + error，不回传部分文档
                BatchRenderResponse failed = new BatchRenderResponse();
                failed.setSuccess(false);
                failed.setError(doc.getError());
                return failed;
            }
            documents.add(doc);
        }

        BatchRenderResponse response = new BatchRenderResponse();
        response.setSuccess(true);
        response.setDocuments(documents);
        return response;
    }

    @PostMapping(value = "/export/pdf", produces = MediaType.APPLICATION_PDF_VALUE)
    public ResponseEntity<byte[]> exportPdf(@RequestBody RenderRequest request) throws Exception {
        byte[] pdf = engine.exportPdf(request);
        return ResponseEntity.ok()
            .header(HttpHeaders.CONTENT_DISPOSITION, "inline; filename=report.pdf")
            .contentType(MediaType.APPLICATION_PDF)
            .body(pdf);
    }

    /**
     * 批量导出 PDF：每份数据独立渲染为一个文档，多文档顺序拼成一份 PDF。
     * 空 batchData 返回 400 {"error": ...}（对齐 .NET ExportPdfBatch）。
     */
    @PostMapping(value = "/export/pdf/batch", produces = MediaType.APPLICATION_PDF_VALUE)
    public ResponseEntity<byte[]> exportPdfBatch(@RequestBody BatchRenderRequest request) {
        try {
            byte[] pdf = engine.exportPdfBatch(request);
            return ResponseEntity.ok()
                .header(HttpHeaders.CONTENT_DISPOSITION, "inline; filename=report-batch.pdf")
                .contentType(MediaType.APPLICATION_PDF)
                .body(pdf);
        } catch (Exception ex) {
            return badRequestWithError(ex);
        }
    }

    @PostMapping(value = "/export/excel",
        produces = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")
    public ResponseEntity<byte[]> exportExcel(@RequestBody RenderRequest request) throws Exception {
        byte[] xlsx = engine.exportExcel(request);
        return ResponseEntity.ok()
            .header(HttpHeaders.CONTENT_DISPOSITION, "inline; filename=report.xlsx")
            .contentType(MediaType.parseMediaType(
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"))
            .body(xlsx);
    }

    /**
     * 批量导出 Excel：每份文档独立 sheet（Doc 1 / Doc 2 / ...）合入同一个 xlsx。
     * 空 batchData 返回 400 {"error": ...}（对齐 .NET ExportExcelBatch）。
     */
    @PostMapping(value = "/export/excel/batch",
        produces = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")
    public ResponseEntity<byte[]> exportExcelBatch(@RequestBody BatchRenderRequest request) {
        try {
            byte[] xlsx = engine.exportExcelBatch(request);
            return ResponseEntity.ok()
                .header(HttpHeaders.CONTENT_DISPOSITION, "inline; filename=report-batch.xlsx")
                .contentType(MediaType.parseMediaType(
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"))
                .body(xlsx);
        } catch (Exception ex) {
            return badRequestWithError(ex);
        }
    }

    /** 错误响应体：JSON {"error": "..."}，字段名对齐 .NET BadRequest(new { error = ... }) */
    private static ResponseEntity<byte[]> badRequestWithError(Exception ex) {
        try {
            byte[] body = new com.fasterxml.jackson.databind.ObjectMapper()
                .writeValueAsBytes(Map.of("error", ex.getMessage() == null ? "" : ex.getMessage()));
            return ResponseEntity.badRequest()
                .contentType(MediaType.APPLICATION_JSON)
                .body(body);
        } catch (Exception ignore) {
            return ResponseEntity.badRequest().body(new byte[0]);
        }
    }

    @PostMapping("/render-by-id/{templateId}")
    public ResponseEntity<?> renderById(@PathVariable String templateId,
                                        @RequestBody(required = false) Map<String, Object> data) {
        Optional<String> templateJson = store.loadById(templateId);
        if (templateJson.isEmpty()) {
            return ResponseEntity.notFound().build();
        }
        RenderRequest req = new RenderRequest();
        req.setTemplateJson(templateJson.get());
        if (data != null) {
            req.setData(toDataMap(data));
        }
        return ResponseEntity.ok(engine.render(req));
    }

    /** 把外部 Map<String,Object> 转成 RenderRequest 需要的 Map<String,List<Map<String,Object>>> */
    @SuppressWarnings("unchecked")
    private static Map<String, List<Map<String, Object>>> toDataMap(Map<String, Object> raw) {
        Map<String, List<Map<String, Object>>> result = new java.util.HashMap<>();
        for (Map.Entry<String, Object> e : raw.entrySet()) {
            Object v = e.getValue();
            if (v instanceof List<?> list) {
                List<Map<String, Object>> rows = new java.util.ArrayList<>();
                for (Object item : list) {
                    if (item instanceof Map<?, ?> m) {
                        rows.add((Map<String, Object>) m);
                    } else {
                        rows.add(Map.of("value", item));
                    }
                }
                result.put(e.getKey(), rows);
            } else {
                result.put(e.getKey(), List.of(Map.of("value", v)));
            }
        }
        return result;
    }

    /** 健康检查端点（方便 Docker k8s 探针） */
    @GetMapping("/health")
    public Map<String, Object> health() {
        return Map.of(
            "status", "UP",
            "autoRestApi", props.isAutoRestApi(),
            "prefix", props.getRestPrefix()
        );
    }
}