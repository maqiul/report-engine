using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ReportEngine.Core;
using ReportEngine.Core.Rendering;
using ReportEngine.Export.Pdf;
using Xunit;

namespace ReportEngine.Export.Pdf.Tests;

/// <summary>
/// 自定义 HTML 元素的 PDF 导出兜底测试（PdfSharp 不渲染富文本，画规范 v1 提取的纯文本）
/// </summary>
public class PdfHtmlElementTests
{
    private static Dictionary<string, List<Dictionary<string, object>>> Data() =>
        new()
        {
            ["ds"] = new List<Dictionary<string, object>>
            {
                new() { ["name"] = "Acme", ["status"] = "PAID" }
            }
        };

    private static ReportTemplate BuildTemplate(Action<Band> setup)
    {
        var t = new ReportTemplate();
        t.Page.Width = 210;
        t.Page.Height = 297;
        t.Page.Margin = new Margin { Top = 15, Bottom = 15, Left = 15, Right = 15 };

        var band = new Band { Type = BandType.Detail, Height = 30, DataSource = "ds" };
        setup(band);
        t.Bands.Add(band);
        return t;
    }

    [Fact]
    public async Task Export_WithHtmlElement_ProducesValidPdf()
    {
        var template = BuildTemplate(band =>
            band.Elements.Add(new HtmlElement
            {
                Html = "<b>{{currentRow.name}}</b> <i>{{currentRow.status}}</i>",
                X = 20, Y = 5, Width = 60, Height = 12,
            }));

        var rendered = await new ReportRenderer(new NoopResolver()).RenderAsync(template, Data());
        var el = Assert.IsType<RenderedHtmlElement>(
            rendered.Pages.SelectMany(p => p.Elements).Single());
        Assert.Equal("Acme PAID", el.Text);

        var bytes = new PdfSharpExporter().Export(rendered);
        Assert.NotEmpty(bytes);
        Assert.Equal((byte)'%', bytes[0]);
        Assert.Equal((byte)'P', bytes[1]);
    }

    [Fact]
    public async Task Export_WithRotatedHtmlElement_ProducesValidPdf()
    {
        var template = BuildTemplate(band =>
            band.Elements.Add(new HtmlElement
            {
                Html = "<span>旋转 HTML</span>",
                X = 20, Y = 5, Width = 60, Height = 12,
                Rotation = 25,
            }));

        var rendered = await new ReportRenderer(new NoopResolver()).RenderAsync(template, Data());
        var bytes = new PdfSharpExporter().Export(rendered);
        Assert.NotEmpty(bytes);
        Assert.Equal((byte)'%', bytes[0]);
    }

    private sealed class NoopResolver : Core.SubReports.ITemplateResolver
    {
        public bool Exists(string templateRef) => false;
        public Task<ReportTemplate> ResolveAsync(string templateRef)
            => throw new NotSupportedException();
    }
}
