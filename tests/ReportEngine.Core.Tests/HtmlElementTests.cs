using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ClosedXML.Excel;
using FluentAssertions;
using ReportEngine.Core;
using ReportEngine.Core.Parsing;
using ReportEngine.Core.Rendering;
using ReportEngine.Export.Excel;
using Xunit;

namespace ReportEngine.Core.Tests;

/// <summary>
/// 自定义 HTML 元素（type:'html'）测试：
///   - HtmlTextExtractor 三端一致规范 v1
///   - TemplateParser 解析/序列化往返
///   - ReportRenderer 表达式替换 + 纯文本提取 + 旋转透传
///   - Excel/PDF 导出纯文本兜底
/// </summary>
public class HtmlElementTests
{
    // ============ HtmlTextExtractor 规范 v1 ============

    [Theory]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("plain", "plain")]
    [InlineData("<b>Hello</b> <i>World</i>", "Hello World")]
    [InlineData("<b>a</b><i>b</i>", "ab")]                    // 标签删除不插空格
    [InlineData("a<br>b", "ab")]                             // br 不转换行（v1）
    [InlineData("a<br/>b", "ab")]
    [InlineData("<script>alert(1)</script>Text", "Text")]    // script 整块删除
    [InlineData("<SCRIPT>x</SCRIPT>Text", "Text")]           // 大小写不敏感
    [InlineData("<style>.a{color:red}</style>X", "X")]
    [InlineData("A &amp; B", "A & B")]
    [InlineData("&lt;tag&gt;", "<tag>")]
    [InlineData("&quot;q&quot; &#39;s&#39;", "\"q\" 's'")]
    [InlineData("a&nbsp;b", "a b")]                          // nbsp → 空格 → 折叠
    [InlineData("A &amp;lt; B", "A &lt; B")]                 // &amp; 最后解码，不二次解码
    [InlineData("  a\n\t  b  ", "a b")]                      // 空白折叠 + Trim
    [InlineData("<p>第一行</p>\n<p>第二行</p>", "第一行 第二行")]
    public void HtmlTextExtractor_Spec_V1(string? html, string expected)
    {
        HtmlTextExtractor.Extract(html).Should().Be(expected);
    }

    // ============ TemplateParser 往返 ============

    [Fact]
    public void Parse_HtmlElement_MapsTypeAndHtmlField()
    {
        var json = """
        {"version":"1.0","bands":[{"type":"detail","height":10,"elements":[
          {"type":"html","html":"<b>{{x}}</b>","x":1,"y":1,"width":50,"height":8,"rotation":15}
        ]}]}
        """;
        var template = new TemplateParser().Parse(json);
        var el = Assert.IsType<HtmlElement>(template.Bands[0].Elements.Single());
        Assert.Equal("<b>{{x}}</b>", el.Html);
        Assert.Equal(15, el.Rotation, 6);
    }

    [Fact]
    public void Serialize_HtmlElement_RoundTrips()
    {
        var template = new ReportTemplate();
        template.Bands.Add(new Band
        {
            Type = BandType.Detail,
            Elements = { new HtmlElement { X = 0, Y = 0, Width = 30, Height = 6, Html = "<p>a</p>" } }
        });

        var parser = new TemplateParser();
        var json = parser.Serialize(template);
        json.Should().MatchRegex("\"type\"\\s*:\\s*\"html\"");

        var reparsed = parser.Parse(json);
        var el = Assert.IsType<HtmlElement>(reparsed.Bands[0].Elements.Single());
        Assert.Equal("<p>a</p>", el.Html);
    }

    [Fact]
    public void Parse_UnknownType_StillThrows()
    {
        var json = """{"bands":[{"type":"detail","height":10,"elements":[{"type":"nope"}]}]}""";
        var act = () => new TemplateParser().Parse(json);
        act.Should().Throw<TemplateParseException>().WithMessage("*Unknown element type*");
    }

    // ============ ReportRenderer ============

    private static ReportTemplate MakeTemplate(params ReportElement[] elements)
    {
        var band = new Band
        {
            Type = BandType.Detail, Height = 20, DataSource = "ds",
            Elements = elements.ToList(),
        };
        return new ReportTemplate
        {
            Page = new PageInfo { Width = 100, Height = 50, Margin = new Margin() },
            DataSources = new List<DataSourceDef> { new DataSourceDef { Name = "ds" } },
            Bands = new List<Band> { band },
        };
    }

    private static Dictionary<string, List<Dictionary<string, object>>> Data(string name, string val)
        => new()
        {
            ["ds"] = new List<Dictionary<string, object>> { new() { ["x"] = name, ["v"] = val } },
        };

    [Fact]
    public async Task Render_HtmlElement_EvaluatesExpressionsAndExtractsText()
    {
        var html = new HtmlElement
        {
            X = 5, Y = 2, Width = 40, Height = 10, Rotation = 30,
            Html = "<b>{{currentRow.x}}</b> <span>{{currentRow.v}}</span>",
        };

        var renderer = new ReportRenderer(new InMemoryTemplateResolver());
        var result = await renderer.RenderAsync(MakeTemplate(html), Data("Acme", "PAID"));

        var el = result.Pages.SelectMany(p => p.Elements).OfType<RenderedHtmlElement>().Single();
        Assert.Equal("<b>Acme</b> <span>PAID</span>", el.Html);
        Assert.Equal("Acme PAID", el.Text);
        Assert.Equal(30, el.Rotation, 6);
        Assert.Equal(40, el.Width, 1);
    }

    [Fact]
    public async Task Render_HtmlElement_VisibleExpression_Respected()
    {
        var html = new HtmlElement
        {
            X = 0, Y = 0, Width = 10, Height = 5,
            VisibleExpression = "false",
            Html = "<p>hidden</p>",
        };

        var renderer = new ReportRenderer(new InMemoryTemplateResolver());
        var result = await renderer.RenderAsync(MakeTemplate(html), Data("a", "YES"));
        Assert.Empty(result.Pages.SelectMany(p => p.Elements).OfType<RenderedHtmlElement>());
    }

    // ============ 导出兜底 ============

    [Fact]
    public void ExcelExport_HtmlElement_WritesExtractedPlainText()
    {
        var report = new RenderedReport
        {
            PageWidth = 210, PageHeight = 297,
            Pages = new List<RenderedPage>
            {
                new RenderedPage
                {
                    PageNumber = 1, TotalPages = 1,
                    Elements = new List<RenderedElement>
                    {
                        new RenderedTextElement { Text = "anchor", X = 10, Y = 5, Width = 20, Height = 8 },
                        new RenderedHtmlElement
                        {
                            Html = "<b>Acme</b> <i>PAID</i>", Text = "Acme PAID",
                            X = 10, Y = 5, Width = 40, Height = 8,
                        },
                    }
                }
            }
        };

        var bytes = new ClosedXmlExporter().Export(report);
        bytes.Should().NotBeEmpty();

        using var wb = new XLWorkbook(new MemoryStream(bytes));
        var found = wb.Worksheets.Any(ws => ws.CellsUsed()
            .Any(c => c.GetString() == "Acme PAID"));
        found.Should().BeTrue("html 元素应写入规范提取的纯文本");
    }
}
