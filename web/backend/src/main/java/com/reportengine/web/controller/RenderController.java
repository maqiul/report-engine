package com.reportengine.web.controller;

import com.reportengine.lib.model.BatchRenderRequest;
import com.reportengine.lib.model.BatchRenderResponse;
import com.reportengine.lib.model.RenderRequest;
import com.reportengine.lib.model.RenderResponse;
import com.reportengine.lib.renderer.ReportRenderer;
import io.swagger.v3.oas.annotations.Operation;
import io.swagger.v3.oas.annotations.tags.Tag;
import org.springframework.web.bind.annotation.*;

import java.util.ArrayList;
import java.util.List;
import java.util.Map;

/**
 * 渲染控制器 - 提供报表预览 API
 */
@RestController
@RequestMapping("/api/render")
@CrossOrigin(origins = {"http://localhost:5173", "http://localhost:3000", "http://127.0.0.1:3000"})
@Tag(name = "报表渲染", description = "解析模板并返回渲染结果（用于前端预览）")
public class RenderController {

    private final ReportRenderer renderer = new ReportRenderer();

    /**
     * 预览报表 - 解析模板并返回渲染结果
     */
    @PostMapping("/preview")
    @Operation(
        summary = "预览报表",
        description = "解析报表模板，按 detail band 展开数据，返回分页后的元素列表（用于前端预览）"
    )
    public RenderResponse preview(@RequestBody RenderRequest request) {
        return renderer.render(request);
    }

    /**
     * 批量预览（mail-merge）- 同一模板渲染多份数据，每份一个文档（页码各自从 1 开始）
     */
    @PostMapping("/preview-batch")
    @Operation(
        summary = "批量预览报表",
        description = "同一模板对 batchData 中每份完整数据独立渲染为一个文档，互不串数据；响应字段 success/error/documents 对齐 .NET WebApi"
    )
    public BatchRenderResponse previewBatch(@RequestBody BatchRenderRequest request) {
        List<Map<String, List<Map<String, Object>>>> batchData =
            request.getBatchData() != null ? request.getBatchData() : List.of();

        List<RenderResponse> documents = new ArrayList<>();
        for (Map<String, List<Map<String, Object>>> data : batchData) {
            RenderResponse doc = renderer.render(new RenderRequest(request.getTemplateJson(), data));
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
}
