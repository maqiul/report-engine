package com.reportengine.lib.renderer;

import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.reportengine.lib.model.RenderRequest;
import com.reportengine.lib.model.RenderResponse;
import com.reportengine.lib.model.RenderResponse.*;

import java.util.ArrayList;
import java.util.Iterator;
import java.util.List;
import java.util.Map;

/**
 * 报表渲染引擎 - 核心渲染逻辑
 * 
 * 使用示例：
 * <pre>
 * ReportRenderer renderer = new ReportRenderer();
 * RenderResponse response = renderer.render(request);
 * </pre>
 */
public class ReportRenderer {

    private final ObjectMapper objectMapper = new ObjectMapper();

    /**
     * 渲染报表
     */
    public RenderResponse render(RenderRequest request) {
        RenderResponse response = new RenderResponse();
        
        try {
            JsonNode template = objectMapper.readTree(request.getTemplateJson());
            
            double pageWidth = 210;
            double pageHeight = 297;
            double marginTop = 0;
            double marginLeft = 0;
            if (template.has("page")) {
                JsonNode page = template.get("page");
                if (page.has("width")) pageWidth = page.get("width").asDouble();
                if (page.has("height")) pageHeight = page.get("height").asDouble();
                if (page.has("margin")) {
                    JsonNode margin = page.get("margin");
                    if (margin.has("top")) marginTop = margin.get("top").asDouble();
                    if (margin.has("left")) marginLeft = margin.get("left").asDouble();
                }
            }
            
            Map<String, List<Map<String, Object>>> data = request.getData();
            
            List<RenderedElementInfo> allElements = new ArrayList<>();
            // 内容区原点 = 页面左上角 + 边距（与 .NET ReportRenderer 落页平移一致）
            double currentY = marginTop;
            int totalPages = 1;
            
            if (template.has("bands")) {
                JsonNode bands = template.get("bands");
                for (JsonNode band : bands) {
                    String bandType = band.has("type") ? band.get("type").asText() : "";
                    double bandHeight = band.has("height") ? band.get("height").asDouble() : 10;
                    
                    if ("detail".equals(bandType) && band.has("dataSource")) {
                        String dsName = band.get("dataSource").asText();
                        List<Map<String, Object>> rows = data.getOrDefault(dsName, new ArrayList<>());
                        
                        for (int i = 0; i < rows.size(); i++) {
                            Map<String, Object> row = rows.get(i);
                            if (band.has("elements")) {
                                for (JsonNode element : band.get("elements")) {
                                    RenderedElementInfo el = renderElement(element, row, currentY, 1, totalPages, marginLeft);
                                    if (el != null) {
                                        allElements.add(el);
                                    }
                                }
                            }
                            currentY += bandHeight;
                        }
                    } else if (!"pageFooter".equals(bandType)) {
                        if (band.has("elements")) {
                            for (JsonNode element : band.get("elements")) {
                                RenderedElementInfo el = renderElement(element, null, currentY, 1, totalPages, marginLeft);
                                if (el != null) {
                                    allElements.add(el);
                                }
                            }
                        }
                        currentY += bandHeight;
                    }
                    // pageFooter band 不在 elements 列表里输出，由导出器单独处理（PDF 用 iText EventHandler 画在每页底部）
                }
            }
            
            PageInfo pageInfo = new PageInfo();
            pageInfo.setPageNumber(1);
            pageInfo.setWidth(pageWidth);
            pageInfo.setHeight(pageHeight);
            pageInfo.setElements(allElements);
            
            List<PageInfo> pages = new ArrayList<>();
            pages.add(pageInfo);
            
            response.setSuccess(true);
            response.setPages(pages);
            response.setTotalPages(totalPages);
            
        } catch (Exception e) {
            response.setSuccess(false);
            response.setError("渲染失败: " + e.getMessage());
        }
        
        return response;
    }
    
    /**
     * 批量渲染（mail-merge 语义）：同一模板，每份数据独立渲染为一个文档，
     * 页码/页眉页脚按各自文档计算，互不串数据。
     * 内部循环复用现有单份 {@link #render(RenderRequest)}，不复制渲染逻辑。
     *
     * @param templateJson 模板 JSON（各份共用）
     * @param batchData    批量数据，每个元素是一份完整数据源集合
     * @return 每份数据对应的渲染结果
     * @throws IllegalArgumentException batchData 为 null 或空（对齐 .NET ArgumentException）
     */
    public List<RenderResponse> renderBatch(String templateJson,
                                            List<Map<String, List<Map<String, Object>>>> batchData) {
        if (batchData == null || batchData.isEmpty()) {
            throw new IllegalArgumentException("batchData must contain at least one payload.");
        }
        List<RenderResponse> documents = new ArrayList<>();
        for (Map<String, List<Map<String, Object>>> data : batchData) {
            documents.add(render(new RenderRequest(templateJson, data)));
        }
        return documents;
    }

    /**
     * 渲染单个元素
     */
    private RenderedElementInfo renderElement(JsonNode element, Map<String, Object> rowData, 
                                               double offsetY, int currentPage, int totalPages, double marginLeft) {
        String type = element.has("type") ? element.get("type").asText() : "text";
        
        RenderedElementInfo el = new RenderedElementInfo();
        el.setType(type);
        el.setX((element.has("x") ? element.get("x").asDouble() : 0) + marginLeft);
        el.setY((element.has("y") ? element.get("y").asDouble() : 0) + offsetY);
        el.setWidth(element.has("width") ? element.get("width").asDouble() : 100);
        el.setHeight(element.has("height") ? element.get("height").asDouble() : 10);
        el.setRotation(element.has("rotation") ? element.get("rotation").asDouble() : 0);
        
        if ("text".equals(type)) {
            String text = element.has("text") ? element.get("text").asText() : "";
            if (rowData != null) {
                text = replaceExpressions(text, rowData);
            }
            text = replaceGlobalVariables(text, currentPage, totalPages);
            el.setText(text);
            el.setAlignment(element.has("alignment") ? element.get("alignment").asText() : "left");

            // 长文本自动换行（canGrow 撑高 / maxLines 截断）— 与 .NET/前端同一规范
            boolean canGrow = element.has("canGrow") && element.get("canGrow").asBoolean();
            int maxLines = element.has("maxLines") ? element.get("maxLines").asInt() : 0;
            double fontSize = 10;
            if (element.has("font") && element.get("font").has("size")) {
                fontSize = element.get("font").get("size").asDouble();
            }
            double elWidth = element.has("width") ? element.get("width").asDouble() : 100;
            double elHeight = element.has("height") ? element.get("height").asDouble() : 10;
            TextWrapper.WrapResult wrap = TextWrapper.wrapAndGrow(text, elWidth, elHeight, fontSize, canGrow, maxLines);
            el.setLines(wrap.lines);
            el.setLineHeight(wrap.lineHeight);
            el.setGrownHeight(wrap.grownHeight);
            
            if (element.has("font")) {
                JsonNode font = element.get("font");
                FontInfo fontInfo = new FontInfo();
                if (font.has("family")) fontInfo.setFamily(font.get("family").asText());
                if (font.has("size")) fontInfo.setSize(font.get("size").asDouble());
                if (font.has("bold")) fontInfo.setBold(font.get("bold").asBoolean());
                if (font.has("italic")) fontInfo.setItalic(font.get("italic").asBoolean());
                if (font.has("underline")) fontInfo.setUnderline(font.get("underline").asBoolean());
                if (font.has("color")) fontInfo.setColor(font.get("color").asText());
                el.setFont(fontInfo);
            }
        } else if ("html".equals(type)) {
            // 自定义 HTML 元素：与 text 元素相同方式做 {{expr}} 替换；
            // text 字段承载 HtmlTextExtractor 三端一致规范 v1 提取的纯文本（对齐 .NET RenderedHtmlElement.Text）。
            String html = element.has("html") ? element.get("html").asText() : "";
            if (rowData != null) {
                html = replaceExpressions(html, rowData);
            }
            html = replaceGlobalVariables(html, currentPage, totalPages);
            el.setHtml(html);
            el.setText(HtmlTextExtractor.extract(html));
        } else if ("line".equals(type)) {
            el.setBorderColor(element.has("color") ? element.get("color").asText() : "#000000");
            el.setBorderWidth(element.has("width") ? element.get("width").asDouble() : 1);
        } else if ("shape".equals(type) || "rect".equals(type)) {
            el.setBackgroundColor(element.has("fillColor") ? element.get("fillColor").asText() : "#FFFFFF");
        } else if ("barcode".equals(type)) {
            String value = element.has("value") ? element.get("value").asText() : "";
            if (rowData != null) {
                value = replaceExpressions(value, rowData);
            }
            el.setText(value);
        }
        
        return el;
    }
    
    /**
     * 替换文本中的表达式 {{currentRow.xxx}}
     */
    private String replaceExpressions(String text, Map<String, Object> rowData) {
        if (text == null || !text.contains("{{")) {
            return text;
        }
        
        String result = text;
        for (Map.Entry<String, Object> entry : rowData.entrySet()) {
            String placeholder = "{{currentRow." + entry.getKey() + "}}";
            String value = entry.getValue() != null ? entry.getValue().toString() : "";
            result = result.replace(placeholder, value);
        }
        
        return result;
    }
    
    /**
     * 替换全局变量 {{page}}, {{totalPages}} 等
     */
    private String replaceGlobalVariables(String text, int currentPage, int totalPages) {
        if (text == null || !text.contains("{{")) {
            return text;
        }
        
        String result = text;
        result = result.replace("{{page}}", String.valueOf(currentPage));
        result = result.replace("{{totalPages}}", String.valueOf(totalPages));
        return result;
    }
}
