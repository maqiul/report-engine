using System.Text.RegularExpressions;

namespace ReportEngine.Core.Rendering;

/// <summary>
/// HTML → 纯文本提取（三端一致规范 v1）。
/// .NET / Java / 前端三端必须按完全相同的步骤实现，用于：
/// 一致性 dump 比对、PDF/Excel 纯文本兜底渲染、前端文本摘要。
///
/// 规范 v1（顺序固定）：
/// 1. 整体删除 script / style 块（含标签内文本），大小写不敏感；
/// 2. 删除其余所有标签 &lt;[^&gt;]*&gt;（替换为空串，不插入空格；br 不转换行）；
/// 3. 解码实体（仅此 6 个，&amp; 放最后避免二次解码）：
///    &amp;nbsp;→空格 &amp;lt;→&lt; &amp;gt;→&gt; &amp;quot;→" &amp;#39;→' &amp;amp;→&amp;；
/// 4. 连续 ASCII 空白 [ \t\r\n\f]+ 折叠为单个空格，再 Trim。
/// null / 空串 → 空串。
/// </summary>
public static class HtmlTextExtractor
{
    private static readonly Regex ScriptStyle =
        new(@"(?is)<(script|style)[^>]*>.*?</(script|style)\s*>", RegexOptions.Compiled);

    private static readonly Regex Tag = new(@"(?s)<[^>]*>", RegexOptions.Compiled);

    private static readonly Regex Whitespace = new(@"[ \t\r\n\f]+", RegexOptions.Compiled);

    public static string Extract(string? html)
    {
        if (string.IsNullOrEmpty(html)) return "";

        var s = ScriptStyle.Replace(html, "");
        s = Tag.Replace(s, "");
        s = s.Replace("&nbsp;", " ")
             .Replace("&lt;", "<")
             .Replace("&gt;", ">")
             .Replace("&quot;", "\"")
             .Replace("&#39;", "'")
             .Replace("&amp;", "&");
        s = Whitespace.Replace(s, " ");
        return s.Trim();
    }
}
