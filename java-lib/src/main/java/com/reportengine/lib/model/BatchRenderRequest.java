package com.reportengine.lib.model;

import java.util.ArrayList;
import java.util.List;
import java.util.Map;

/**
 * 批量渲染请求（mail-merge）：同一模板 + 多份完整数据。
 * 每个 batchData 元素是一份完整数据源集合，渲染为一个独立文档。
 * 字段名 templateJson/batchData 与 .NET WebApi 契约（camelCase）一致。
 */
public class BatchRenderRequest {
    private String templateJson;
    private List<Map<String, List<Map<String, Object>>>> batchData = new ArrayList<>();

    public BatchRenderRequest() {}

    public BatchRenderRequest(String templateJson, List<Map<String, List<Map<String, Object>>>> batchData) {
        this.templateJson = templateJson;
        this.batchData = batchData;
    }

    public String getTemplateJson() { return templateJson; }
    public void setTemplateJson(String templateJson) { this.templateJson = templateJson; }

    public List<Map<String, List<Map<String, Object>>>> getBatchData() { return batchData; }
    public void setBatchData(List<Map<String, List<Map<String, Object>>>> batchData) { this.batchData = batchData; }
}
