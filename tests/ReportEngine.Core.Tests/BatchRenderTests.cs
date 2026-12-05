using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ClosedXML.Excel;
using FluentAssertions;
using ReportEngine.Core;
using ReportEngine.Core.Rendering;
using ReportEngine.Export.Excel;
using Xunit;

namespace ReportEngine.Core.Tests;

/// <summary>
/// 批量预览/导出（mail-merge）.NET 侧测试：
///   - RenderBatchAsync：每份数据一个文档，页码各自从 1 开始
///   - ClosedXmlExporter.ExportBatch：多文档 sheet 组（Doc N / Doc N Page M）
/// </summary>
public class BatchRenderTests
{
    // A4 几何（210×297，默认边距 10 → 可用高 277），detail 100mm：3 行跨 2 页、1 行 1 页
    private static ReportTemplate MakeTemplate(double detailHeight = 100)
    {
        var band = new Band
        {
            Type = BandType.Detail, Height = detailHeight, DataSource = "ds",
            Elements =
            {
                new TextElement { X = 0, Y = 0, Width = 40, Height = 8, Text = "{{currentRow.name}}" },
            },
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
    public async Task RenderBatch_TwoPayloads_ProduceIndependentDocs()
    {
        var renderer = new ReportRenderer(new InMemoryTemplateResolver());
        var docs = await renderer.RenderBatchAsync(MakeTemplate(), new[]
        {
            Payload("A1", "A2", "A3"),   // 3 行 × 100mm / 可用高 277 → 2 页
            Payload("B1"),               // 1 页
        });

        docs.Count.Should().Be(2);
        docs[0].Pages.Count.Should().Be(2);
        docs[1].Pages.Count.Should().Be(1);

        // 页码各自从 1 开始，TotalPages 按各自文档
        docs[0].Pages.Select(p => p.PageNumber).Should().Equal(1, 2);
        docs[1].Pages.Select(p => p.PageNumber).Should().Equal(1);
        docs[0].Pages.Should().AllSatisfy(p => p.TotalPages.Should().Be(2));
        docs[1].Pages.Should().AllSatisfy(p => p.TotalPages.Should().Be(1));
    }

    [Fact]
    public async Task RenderBatch_PayloadTexts_NotCrossContaminated()
    {
        var renderer = new ReportRenderer(new InMemoryTemplateResolver());
        var docs = await renderer.RenderBatchAsync(MakeTemplate(10), new[]
        {
            Payload("Acme"),
            Payload("Globex"),
        });

        TextsOf(docs[0]).Should().Contain("Acme").And.NotContain("Globex");
        TextsOf(docs[1]).Should().Contain("Globex").And.NotContain("Acme");
    }

    [Fact]
    public async Task RenderBatch_Empty_ReturnsEmptyList()
    {
        var renderer = new ReportRenderer(new InMemoryTemplateResolver());
        var docs = await renderer.RenderBatchAsync(MakeTemplate(), Array.Empty<Dictionary<string, List<Dictionary<string, object>>>>());
        docs.Should().BeEmpty();
    }

    private static List<string> TextsOf(RenderedReport report)
        => report.Pages.SelectMany(p => p.Elements).OfType<RenderedTextElement>().Select(t => t.Text).ToList();

    // ============ Excel 批量导出 ============

    [Fact]
    public async Task ExportBatch_Excel_OneSheetGroupPerDoc()
    {
        var renderer = new ReportRenderer(new InMemoryTemplateResolver());
        var docs = await renderer.RenderBatchAsync(MakeTemplate(), new[]
        {
            Payload("A1", "A2", "A3"),   // 2 页
            Payload("B1"),                // 1 页
        });

        var bytes = new ClosedXmlExporter().ExportBatch(docs);
        bytes.Should().NotBeEmpty();

        using var wb = new XLWorkbook(new MemoryStream(bytes));
        var names = wb.Worksheets.Select(ws => ws.Name).ToList();
        names.Should().Equal("Doc 1 Page 1", "Doc 1 Page 2", "Doc 2");

        var doc1Texts = wb.Worksheets
            .Where(ws => ws.Name.StartsWith("Doc 1"))
            .SelectMany(ws => ws.CellsUsed().Select(c => c.GetString())).ToList();
        doc1Texts.Should().Contain("A1").And.Contain("A2").And.NotContain("B1");
    }

    [Fact]
    public void ExportBatch_Excel_Empty_Throws()
    {
        var act = () => new ClosedXmlExporter().ExportBatch(Array.Empty<RenderedReport>());
        act.Should().Throw<ArgumentException>();
    }
}
