package com.reportengine.lib.renderer;

import java.util.regex.Pattern;

/**
 * HTML → 纯文本提取（三端一致规范 v1）
 *
 * <p>规范（.NET / Java / 前端必须完全一致，用于一致性 dump 比对、PDF/Excel 纯文本兜底渲染、
 * 前端文本摘要）。顺序固定：
 * <ol>
 *   <li>整体删除 script / style 块（含标签内文本），大小写不敏感、跨行；</li>
 *   <li>删除其余所有标签 &lt;[^&gt;]*&gt;（替换为空串，不插入空格；br 不转换行）；</li>
 *   <li>按序解码实体（仅此 6 个，&amp;amp; 放最后避免二次解码）：
 *       &amp;nbsp;→空格 &amp;lt;→&lt; &amp;gt;→&gt; &amp;quot;→" &amp;#39;→' &amp;amp;→&amp;；</li>
 *   <li>连续 ASCII 空白 [ \t\r\n\f]+ 折叠为单个空格（不用 \s，避免 unicode 差异），再 trim。</li>
 * </ol>
 * null / 空串 → 空串。
 */
public final class HtmlTextExtractor {

    /** 步骤 1：script/style 整块删除（大小写不敏感 + 跨行） */
    private static final Pattern SCRIPT_STYLE =
            Pattern.compile("(<(script|style)[^>]*>).*?(</(script|style)\\s*>)",
                    Pattern.CASE_INSENSITIVE | Pattern.DOTALL);

    /** 步骤 2：其余所有标签（跨行匹配） */
    private static final Pattern TAG = Pattern.compile("<[^>]*>", Pattern.DOTALL);

    /** 步骤 4：连续 ASCII 空白（不含 unicode 空白） */
    private static final Pattern WHITESPACE = Pattern.compile("[ \\t\\r\\n\\f]+");

    private HtmlTextExtractor() {
    }

    /** 按三端一致规范 v1 从 HTML 提取纯文本 */
    public static String extract(String html) {
        if (html == null || html.isEmpty()) {
            return "";
        }

        String s = SCRIPT_STYLE.matcher(html).replaceAll("");
        s = TAG.matcher(s).replaceAll("");
        s = s.replace("&nbsp;", " ")
             .replace("&lt;", "<")
             .replace("&gt;", ">")
             .replace("&quot;", "\"")
             .replace("&#39;", "'")
             .replace("&amp;", "&");
        s = WHITESPACE.matcher(s).replaceAll(" ");
        return s.trim();
    }
}
