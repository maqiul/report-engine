using System;
using System.Collections.Generic;
using ReportEngine.Core.Rendering;
using ReportEngine.Viewer.Wpf;
using Xunit;

namespace ReportEngine.WpfSample.Tests;

/// <summary>
/// Viewer.Wpf 控件批量模式（mail-merge）行为测试：
/// SetReports 文档切换、页码按文档独立、单份模式兼容、空批断言。
/// </summary>
public class WpfViewerBatchTest
{
    private static RenderedReport MakeDoc(int pageCount)
    {
        var doc = new RenderedReport { PageWidth = 210, PageHeight = 297 };
        for (int i = 0; i < pageCount; i++)
            doc.Pages.Add(new RenderedPage { PageNumber = i + 1, TotalPages = pageCount });
        return doc;
    }

    [StaFact]
    public void SetReports_ExposesDocumentCount_And_InitialDoc()
    {
        var viewer = new ReportViewerControl();
        viewer.SetReports(new List<RenderedReport> { MakeDoc(3), MakeDoc(1) });

        Assert.Equal(2, viewer.TotalDocuments);
        Assert.Equal(0, viewer.CurrentDocument);
        Assert.Equal(3, viewer.TotalPages); // 当前文档=doc0，3 页
        Assert.Equal(0, viewer.CurrentPage);
    }

    [StaFact]
    public void CurrentDocument_Switch_Resets_Page_To_Zero_And_Isolates_Pagination()
    {
        var viewer = new ReportViewerControl();
        viewer.SetReports(new List<RenderedReport> { MakeDoc(3), MakeDoc(2) });

        viewer.CurrentPage = 2;
        Assert.Equal(2, viewer.CurrentPage);

        viewer.CurrentDocument = 1;
        Assert.Equal(1, viewer.CurrentDocument);
        Assert.Equal(0, viewer.CurrentPage);   // 切文档回第 1 页
        Assert.Equal(2, viewer.TotalPages);    // doc1 只有 2 页，页循环互不串

        viewer.CurrentPage = 99; // 越界应被钳到当前文档末页
        Assert.Equal(1, viewer.CurrentPage);
    }

    [StaFact]
    public void CurrentDocument_Clamps_Over_End()
    {
        var viewer = new ReportViewerControl();
        viewer.SetReports(new List<RenderedReport> { MakeDoc(1), MakeDoc(1), MakeDoc(1) });

        viewer.CurrentDocument = 99;
        Assert.Equal(2, viewer.CurrentDocument);
        viewer.CurrentDocument = -5;
        Assert.Equal(0, viewer.CurrentDocument);
    }

    [StaFact]
    public void SetReports_Empty_Throws_And_Keeps_Previous_State()
    {
        var viewer = new ReportViewerControl();
        viewer.SetReport(MakeDoc(2));

        Assert.Throws<ArgumentException>(() => viewer.SetReports(new List<RenderedReport>()));
        Assert.Throws<ArgumentNullException>(() => viewer.SetReports(null!));
        Assert.Equal(2, viewer.TotalPages); // 状态未被破坏
    }

    [StaFact]
    public void SetReport_After_Batch_Returns_To_Single_Mode()
    {
        var viewer = new ReportViewerControl();
        viewer.SetReports(new List<RenderedReport> { MakeDoc(1), MakeDoc(2) });
        Assert.Equal(2, viewer.TotalDocuments);

        viewer.SetReport(MakeDoc(4));
        Assert.Equal(1, viewer.TotalDocuments);
        Assert.Equal(4, viewer.TotalPages);

        // 单份模式下文档切换无效，不抛异常
        viewer.CurrentDocument = 1;
        Assert.Equal(0, viewer.CurrentDocument);
    }

    [StaFact]
    public void DocBar_NextPrev_Buttons_Click_Changes_Document()
    {
        var viewer = new ReportViewerControl();
        viewer.SetReports(new List<RenderedReport> { MakeDoc(1), MakeDoc(1), MakeDoc(1) });

        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var next = (System.Windows.Controls.Button)typeof(ReportViewerControl).GetField("_btnDocNext", flags)!.GetValue(viewer)!;
        var prev = (System.Windows.Controls.Button)typeof(ReportViewerControl).GetField("_btnDocPrev", flags)!.GetValue(viewer)!;

        next.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        Assert.Equal(1, viewer.CurrentDocument);
        next.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        Assert.Equal(2, viewer.CurrentDocument);
        prev.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        Assert.Equal(1, viewer.CurrentDocument);
    }
}
