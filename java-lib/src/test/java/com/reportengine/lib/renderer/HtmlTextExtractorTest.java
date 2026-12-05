package com.reportengine.lib.renderer;

import org.junit.jupiter.api.DisplayName;
import org.junit.jupiter.api.Test;

import static org.junit.jupiter.api.Assertions.*;

/**
 * HtmlTextExtractor 测试 — 逐条覆盖三端一致规范 v1 的全部用例
 * （与 .NET ReportEngine.Core.Tests 的 HtmlTextExtractor 用例完全一致）。
 */
class HtmlTextExtractorTest {

    // ==================== 输入边界 ====================

    @Test
    @DisplayName("null 应返回空串")
    void nullReturnsEmpty() {
        assertEquals("", HtmlTextExtractor.extract(null));
    }

    @Test
    @DisplayName("空串应返回空串")
    void emptyReturnsEmpty() {
        assertEquals("", HtmlTextExtractor.extract(""));
    }

    // ==================== 步骤 2：标签删除（替换为空串，不插空格） ====================

    @Test
    @DisplayName("标签间空格应保留")
    void tagsWithSpace() {
        assertEquals("Hello World", HtmlTextExtractor.extract("<b>Hello</b> <i>World</i>"));
    }

    @Test
    @DisplayName("相邻标签不应插入空格")
    void adjacentTagsNoSpace() {
        assertEquals("ab", HtmlTextExtractor.extract("<b>a</b><i>b</i>"));
    }

    @Test
    @DisplayName("br 不应转换行")
    void brNoNewline() {
        assertEquals("ab", HtmlTextExtractor.extract("a<br>b"));
        assertEquals("ab", HtmlTextExtractor.extract("a<br/>b"));
    }

    // ==================== 步骤 1：script/style 整块删除 ====================

    @Test
    @DisplayName("script 块应整体删除")
    void scriptRemoved() {
        assertEquals("Text", HtmlTextExtractor.extract("<script>alert(1)</script>Text"));
    }

    @Test
    @DisplayName("script 标签大小写不敏感")
    void scriptCaseInsensitive() {
        assertEquals("Text", HtmlTextExtractor.extract("<SCRIPT>x</SCRIPT>Text"));
    }

    @Test
    @DisplayName("style 块应整体删除（含跨行内容）")
    void styleRemoved() {
        assertEquals("X", HtmlTextExtractor.extract("<style>.a{color:red}</style>X"));
        assertEquals("X", HtmlTextExtractor.extract("<style>\n.a {\n  color: red;\n}\n</style>X"));
    }

    // ==================== 步骤 3：实体解码（仅此 6 个，&amp; 放最后） ====================

    @Test
    @DisplayName("&amp; 应解码为 &")
    void decodeAmp() {
        assertEquals("A & B", HtmlTextExtractor.extract("A &amp; B"));
    }

    @Test
    @DisplayName("&lt; &gt; 应解码为尖括号")
    void decodeLtGt() {
        assertEquals("<tag>", HtmlTextExtractor.extract("&lt;tag&gt;"));
    }

    @Test
    @DisplayName("&quot; &#39; 应解码为引号")
    void decodeQuotes() {
        assertEquals("\"q\" 's'", HtmlTextExtractor.extract("&quot;q&quot; &#39;s&#39;"));
    }

    @Test
    @DisplayName("&nbsp; 应解码为空格并参与折叠")
    void decodeNbsp() {
        assertEquals("a b", HtmlTextExtractor.extract("a&nbsp;b"));
    }

    @Test
    @DisplayName("&amp; 放最后解码，不应二次解码")
    void noDoubleDecode() {
        assertEquals("A &lt; B", HtmlTextExtractor.extract("A &amp;lt; B"));
    }

    // ==================== 步骤 4：ASCII 空白折叠 + trim ====================

    @Test
    @DisplayName("连续空白应折叠为单个空格并 trim")
    void collapseWhitespace() {
        assertEquals("a b", HtmlTextExtractor.extract("  a\n\t  b  "));
    }

    @Test
    @DisplayName("块级元素间换行应折叠为空格")
    void blockElementsCollapseToSpace() {
        assertEquals("第一行 第二行", HtmlTextExtractor.extract("<p>第一行</p>\n<p>第二行</p>"));
    }

    // ==================== 组合场景 ====================

    @Test
    @DisplayName("多步骤组合：script + 标签 + 实体 + 空白")
    void combined() {
        assertEquals("Hello & World",
                HtmlTextExtractor.extract("<script>bad()</script><div class=\"a\"> <b>Hello</b>&nbsp;&amp; <i>World</i>\n</div>"));
    }
}
