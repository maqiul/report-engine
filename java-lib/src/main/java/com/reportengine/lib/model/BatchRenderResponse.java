package com.reportengine.lib.model;

import java.util.ArrayList;
import java.util.List;

/**
 * 批量渲染响应：每份数据一个 RenderResponse（对齐 .NET BatchRenderResponse）。
 * 序列化字段 success/error/documents/totalDocuments，与 ASP.NET camelCase 输出一致。
 */
public class BatchRenderResponse {
    private boolean success;
    private String error;
    private List<RenderResponse> documents = new ArrayList<>();

    public boolean isSuccess() { return success; }
    public void setSuccess(boolean success) { this.success = success; }

    public String getError() { return error; }
    public void setError(String error) { this.error = error; }

    public List<RenderResponse> getDocuments() { return documents; }
    public void setDocuments(List<RenderResponse> documents) { this.documents = documents; }

    /** 文档总数（只读派生字段，对齐 .NET TotalDocuments） */
    public int getTotalDocuments() { return documents == null ? 0 : documents.size(); }
}
