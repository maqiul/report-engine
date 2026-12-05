using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ReportEngine.Core;
using ReportEngine.Core.Rendering;
using ReportEngine.Export.Pdf;
using Xunit;

namespace ReportEngine.Export.Pdf.Tests;

/// <summary>
/// 批量导出 PDF：多个渲染文档顺序拼成一份 PDF，页数 = 各文档页数之和
/// </summary>
public class BatchExportPdfTests
{
    private static ReportTemplate MakeTemplate()
    {
        var band = new Band
        {
            Type = BandType.Detail, Height = 100, DataSource = "ds",
            Elements = { new TextElement { X = 0, Y = 0, Width = 40, Height = 8, Text = "{{currentRow.name}}" } },
        };
        return new ReportTemplate
        {
            Page = new PageInfo { Width = 210, Height = 297 },
            DataSources = new List<DataSourceDef> { new DataSourceDef { Name = "ds" } },
            Bands = new List<Band> { band },
        };
    }

    private static Dictionary<string, List<Dictionary<string, object>>> Payload(params string[] names)
        => new()
        {
            ["ds"] = names.Select(n => new Dictionary<string, object> { ["name"] = n }).ToList(),
        };

    [Fact]
    public async Task ExportBatch_TwoDocs_PageCountIsSum()
    {
        var renderer = new ReportRenderer(new NoopResolver());
        var docs = await renderer.RenderBatchAsync(MakeTemplate(), new[]
        {
            Payload("A1", "A2", "A3"),  // 2 页
            Payload("B1"),              // 1 页
        });

        var bytes = new PdfSharpExporter().ExportBatch(docs);
        Assert.NotEmpty(bytes);
        Assert.Equal((byte)'%', bytes[0]);

        // PdfSharpCore 无读取 API，用页对象字典计数：/Type /Page（排除 /Pages）
        var text = System.Text.Encoding.GetEncoding("ISO-8859-1").GetString(bytes);
        int pages = System.Text.RegularExpressions.Regex.Matches(text, "/Type\\s*/Page\\b(?!s)").Count;
        Assert.Equal(3, pages);
    }

    [Fact]
    public void ExportBatch_Empty_Throws()
    {
        Assert.Throws<System.ArgumentException>(
            () => new PdfSharpExporter().ExportBatch(new List<RenderedReport>()));
    }

    private sealed class NoopResolver : Core.SubReports.ITemplateResolver
    {
        public bool Exists(string templateRef) => false;
        public Task<ReportTemplate> ResolveAsync(string templateRef)
            => throw new System.NotSupportedException();
    }
}
