using System.Collections.Generic;
using System.Windows;
using ReportEngine.Core.Rendering;
using ReportEngine.Viewer.Wpf;

namespace ReportEngine.Designer.Wpf;

/// <summary>
/// 批量预览窗口（mail-merge）：宿主 Viewer.Wpf 的 ReportViewerControl，
/// SetReports 进入批量模式后工具条出现 ‹ i/N › 文档切换，页码按各文档独立。
/// </summary>
internal sealed class BatchPreviewWindow : Window
{
    private BatchPreviewWindow(string title, IReadOnlyList<RenderedReport> docs)
    {
        Title = title;
        Width = 1000;
        Height = 720;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var viewer = new ReportViewerControl();
        viewer.SetReports(docs);
        Content = viewer;
    }

    public static void ShowDocs(Window owner, IReadOnlyList<RenderedReport> docs, string sourceFileName)
    {
        var win = new BatchPreviewWindow(
            $"批量预览 (mail-merge) — {docs.Count} 个文档 · {sourceFileName}", docs)
        {
            Owner = owner
        };
        win.Show();
    }
}
