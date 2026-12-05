package com.reportengine.lib.renderer;

import com.reportengine.lib.model.RenderRequest;
import com.reportengine.lib.model.RenderResponse;
import com.reportengine.lib.model.RenderResponse.RenderedElementInfo;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.DisplayName;
import org.junit.jupiter.api.Test;

import java.util.*;

import static org.junit.jupiter.api.Assertions.*;

/**
 * ReportRenderer 自定义 HTML 元素（type="html"）测试
 * —— 对齐 .NET RenderHtmlElement：表达式替换 + HtmlTextExtractor 规范 v1 提取纯文本 + Rotation 透传。
 */
class HtmlElementRenderTest {

    private ReportRenderer renderer;

    @BeforeEach
    void setUp() {
        renderer = new ReportRenderer();
    }

    private RenderResponse render(String template, Map<String, List<Map<String, Object>>> data) {
        return renderer.render(new RenderRequest(template, data));
    }

    @Test
    @DisplayName("html 元素应做 {{currentRow.xxx}} 替换并提取纯文本")
    void shouldReplaceExpressionsAndExtractText() {
        String template = "{\n" +
            "  \"bands\":[{" +
            "    \"type\":\"detail\"," +
            "    \"height\":10," +
            "    \"dataSource\":\"orders\"," +
            "    \"elements\":[{\"type\":\"html\",\"x\":0,\"y\":0,\"width\":60,\"height\":2," +
            "      \"html\":\"<b>No:</b> {{currentRow.id}}\"}]" +
            "  }]}";
        Map<String, List<Map<String, Object>>> data = new HashMap<>();
        Map<String, Object> row = new LinkedHashMap<>();
        row.put("id", "SO-001");
        data.put("orders", List.of(row));

        RenderResponse resp = render(template, data);
        assertTrue(resp.isSuccess(), () -> "render failed: " + resp.getError());

        RenderedElementInfo el = resp.getPages().get(0).getElements().get(0);
        assertEquals("html", el.getType());
        assertEquals("<b>No:</b> SO-001", el.getHtml());
        assertEquals("No: SO-001", el.getText());
    }

    @Test
    @DisplayName("html 元素应替换 {{page}}/{{totalPages}} 全局变量")
    void shouldReplaceGlobalVariables() {
        String template = "{\n" +
            "  \"bands\":[{\"type\":\"title\",\"height\":10,\"elements\":[" +
            "    {\"type\":\"html\",\"x\":0,\"y\":0,\"width\":60,\"height\":2," +
            "      \"html\":\"第 <b>{{page}}</b> / {{totalPages}} 页\"}" +
            "  ]}]}";
        RenderResponse resp = render(template, new HashMap<>());

        RenderedElementInfo el = resp.getPages().get(0).getElements().get(0);
        assertEquals("第 1 / 1 页", el.getText());
        assertEquals("第 <b>1</b> / 1 页", el.getHtml());
    }

    @Test
    @DisplayName("html 元素 rotation 应透传")
    void shouldPassThroughRotation() {
        String template = "{\n" +
            "  \"bands\":[{\"type\":\"title\",\"height\":10,\"elements\":[" +
            "    {\"type\":\"html\",\"x\":0,\"y\":0,\"width\":60,\"height\":2,\"rotation\":15," +
            "      \"html\":\"<i>x</i>\"}" +
            "  ]}]}";
        RenderResponse resp = render(template, new HashMap<>());

        RenderedElementInfo el = resp.getPages().get(0).getElements().get(0);
        assertEquals(15.0, el.getRotation());
        assertEquals("x", el.getText());
    }

    @Test
    @DisplayName("缺 rotation 应为 0")
    void rotationDefaultsToZero() {
        String template = "{\n" +
            "  \"bands\":[{\"type\":\"title\",\"height\":10,\"elements\":[" +
            "    {\"type\":\"html\",\"x\":0,\"y\":0,\"width\":60,\"height\":2,\"html\":\"<b>x</b>\"}" +
            "  ]}]}";
        RenderResponse resp = render(template, new HashMap<>());

        assertEquals(0.0, resp.getPages().get(0).getElements().get(0).getRotation());
    }

    @Test
    @DisplayName("缺 html 字段应按空串处理")
    void missingHtmlFieldIsEmpty() {
        String template = "{\n" +
            "  \"bands\":[{\"type\":\"title\",\"height\":10,\"elements\":[" +
            "    {\"type\":\"html\",\"x\":0,\"y\":0,\"width\":60,\"height\":2}" +
            "  ]}]}";
        RenderResponse resp = render(template, new HashMap<>());

        RenderedElementInfo el = resp.getPages().get(0).getElements().get(0);
        assertEquals("html", el.getType());
        assertEquals("", el.getHtml());
        assertEquals("", el.getText());
    }

    @Test
    @DisplayName("非 detail band 不应替换 currentRow 占位符（与 text 元素同规则）")
    void shouldNotReplaceCurrentRowInNonDetailBand() {
        String template = "{\n" +
            "  \"bands\":[{\"type\":\"title\",\"height\":10,\"elements\":[" +
            "    {\"type\":\"html\",\"x\":0,\"y\":0,\"width\":60,\"height\":2," +
            "      \"html\":\"<b>{{currentRow.id}}</b>\"}" +
            "  ]}]}";
        RenderResponse resp = render(template, new HashMap<>());

        assertEquals("{{currentRow.id}}", resp.getPages().get(0).getElements().get(0).getText());
    }

    @Test
    @DisplayName("html 元素含 script/style 时提取文本应剔除整块")
    void shouldExtractWithoutScriptStyle() {
        String template = "{\n" +
            "  \"bands\":[{\"type\":\"title\",\"height\":10,\"elements\":[" +
            "    {\"type\":\"html\",\"x\":0,\"y\":0,\"width\":60,\"height\":2," +
            "      \"html\":\"<script>alert(1)</script><style>.a{}</style><b>OK</b>&nbsp;&amp;ok\"}" +
            "  ]}]}";
        RenderResponse resp = render(template, new HashMap<>());

        assertEquals("OK &ok", resp.getPages().get(0).getElements().get(0).getText());
    }
}
