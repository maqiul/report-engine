using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Win32;
using ReportEngine.Core.Rendering;
using ReportEngine.Core.SubReports;

namespace ReportEngine.Designer.Wpf
{
    /// <summary>
    /// mail-merge 批量入口：批量预览（独立窗口，Viewer.Wpf ‹ i/N › 文档切换）
    /// + 批量导出 PDF/Excel。批量数据 = 顶层数组 JSON，每份 payload 一个独立文档。
    /// 与「批量导出PDF+Excel」（单文档双格式）是两回事。
    /// </summary>
    public partial class MainWindow
    {
        private List<Dictionary<string, List<Dictionary<string, object>>>>? _batchPayloads;
        private string? _batchFilePath;

        private void BatchPreview()
        {
            if (_template == null)
            {
                MessageBox.Show("请先打开或新建模板。", "批量预览", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            try
            {
                if (!TryPickBatchPayloads(out var payloads, out var fileName)) return;

                var resolver = new FileSystemTemplateResolver(Path.GetDirectoryName(_currentFilePath) ?? ".");
                var renderer = new ReportRenderer(resolver);
                var docs = renderer.RenderBatchAsync(_template, payloads).GetAwaiter().GetResult();

                _batchPayloads = payloads;
                _batchFilePath = fileName;
                BatchPreviewWindow.ShowDocs(this, docs, Path.GetFileName(fileName!));
                _statusText.Text = $"批量预览: {docs.Count} 个文档（页数 {string.Join("/", docs.Select(d => d.Pages.Count))}）· {Path.GetFileName(fileName!)}";
            }
            catch (Exception ex)
            {
                MessageBox.Show("批量预览失败: " + ex.Message, "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void BatchExportPdf()
        {
            _statusText.Text = "正在批量导出 PDF...";
            await ExportMailMergeAsync(excel: false);
        }

        private async void BatchExportExcel()
        {
            _statusText.Text = "正在批量导出 Excel...";
            await ExportMailMergeAsync(excel: true);
        }

        private async Task ExportMailMergeAsync(bool excel)
        {
            if (_template == null)
            {
                MessageBox.Show("请先打开或新建模板。", "批量导出", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            try
            {
                if (!TryPickBatchPayloads(out var payloads, out var fileName)) return;

                var dir = Path.GetDirectoryName(_currentFilePath);
                await ReportFileExporter.ExportMailMergeAsync(_template, payloads, _currentFilePath, excel, path =>
                {
                    _batchPayloads = payloads;
                    _batchFilePath = fileName;
                    _statusText.Text = $"批量{(excel ? "Excel" : "PDF")}已导出: " + Path.GetFileName(path);
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show("批量导出失败: " + ex.Message, "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 选择批量数据 JSON。已加载过则确认复用（数据文件不变、模板改动仍会重新渲染）。
        /// </summary>
        private bool TryPickBatchPayloads(
            out List<Dictionary<string, List<Dictionary<string, object>>>> payloads,
            out string? fileName)
        {
            payloads = null!;
            fileName = null;

            var reuse = _batchPayloads is { Count: > 0 } && !string.IsNullOrEmpty(_batchFilePath)
                && File.Exists(_batchFilePath)
                && MessageBox.Show(
                    $"复用已加载的批量数据:\n{_batchFilePath}\n（{_batchPayloads!.Count} 份）\n\n" +
                    "是 = 继续使用，否 = 重新选择 JSON 文件",
                    "批量数据", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

            string path;
            if (reuse)
            {
                path = _batchFilePath!;
                payloads = _batchPayloads!;
            }
            else
            {
                var dlg = new OpenFileDialog
                {
                    Title = "选择批量数据 JSON（顶层数组 = 多份 payload）",
                    Filter = "JSON 文件 (*.json)|*.json|所有文件 (*.*)|*.*",
                    InitialDirectory = !string.IsNullOrEmpty(_currentFilePath)
                        ? Path.GetDirectoryName(_currentFilePath)
                        : null,
                };
                if (dlg.ShowDialog() != true) return false;

                path = dlg.FileName;
                payloads = BatchDataLoader.LoadFile(path);
            }

            fileName = path;
            return true;
        }
    }
}
