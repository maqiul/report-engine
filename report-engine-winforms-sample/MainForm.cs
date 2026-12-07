using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using ReportEngine.Core;
using ReportEngine.Core.Parsing;
using ReportEngine.Core.Rendering;
using ReportEngine.Core.SubReports;
using ReportEngine.Export.Excel;
using ReportEngine.Export.Pdf;
using ReportEngine.Viewer.WinForms;

namespace ReportEngine.WinFormsSample;

/// <summary>
/// ReportEngine WinForms 集成示例
///
/// 演示（对称 WPF sample）：
///   1. 读取 .rptx 模板（JSON） → ReportTemplate
///   2. 传入数据 → RenderAsync → RenderedReport → viewer.SetReport
///   3. 替换标题 / 保存 JSON / 导出 PDF / 导出 Excel
///
/// 注意：WinForms 版 ReportViewerControl 自带工具栏（首页/翻页/缩放/适合宽度/打印），
///       所以本示例无需再做翻页控件，专注 5 个业务操作按钮。
/// </summary>
public class MainForm : Form
{
    private readonly TemplateParser _parser = new();
    private readonly ITemplateResolver _resolver;
    private readonly ReportRenderer _renderer;
    private ReportTemplate? _currentTemplate;
    private List<RenderedReport>? _batchDocs;

    private readonly ReportViewerControl _viewer = new();
    private readonly TextBox _txtStatus = new();
    private readonly Button _btnLoad = MakeButton("1. 加载模板 + 渲染预览");
    private readonly Button _btnEditTitle = MakeButton("2. 替换标题后重新渲染");
    private readonly Button _btnSaveJson = MakeButton("3. 保存当前模板为 JSON");
    private readonly Button _btnExportPdf = MakeButton("4. 导出 PDF");
    private readonly Button _btnExportExcel = MakeButton("5. 导出 Excel");
    private readonly Button _btnBatchPreview = MakeButton("6. 批量预览 (mail-merge)");
    private readonly Button _btnBatchPdf = MakeButton("7. 批量导出 PDF");
    private readonly Button _btnBatchExcel = MakeButton("8. 批量导出 Excel");

    public MainForm()
    {
        Text = "ReportEngine WinForms Sample - 模板读取/替换/预览/导出";
        // 布局常量按 96 DPI 设计，进程 DPI 感知后统一乘缩放系数，避免高 DPI 下窗口过大或过小
        float s = DeviceDpi / 96f;
        int S(int v) => (int)Math.Round(v * s);

        var work = Screen.PrimaryScreen!.WorkingArea;
        ClientSize = new Size(Math.Min(S(1100), work.Width - S(40)), Math.Min(S(720), work.Height - S(40)));
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Microsoft YaHei UI", 9f);

        var templatesDir = Path.Combine(AppContext.BaseDirectory, "Templates");
        _resolver = new FileSystemTemplateResolver(templatesDir);
        _renderer = new ReportRenderer(_resolver);

        // ---- 左侧控制面板 ----
        var left = new Panel
        {
            Dock = DockStyle.Left,
            Width = S(340),
            Padding = new Padding(S(14)),
            BackColor = Color.FromArgb(245, 245, 245)
        };

        var lblTitle = new Label
        {
            Text = "ReportEngine WinForms Sample",
            Font = new Font("Microsoft YaHei UI", 12f, FontStyle.Bold),
            Location = new Point(S(14), S(10)),
            AutoSize = true
        };
        var lblHint = new Label
        {
            Text = "演示：模板读取 + 替换 + 预览 + 导出",
            ForeColor = Color.DimGray,
            Location = new Point(S(14), S(32)),
            AutoSize = true
        };

        _btnEditTitle.Enabled = false;
        _btnSaveJson.Enabled = false;
        _btnExportPdf.Enabled = false;
        _btnExportExcel.Enabled = false;
        _btnBatchPdf.Enabled = false;
        _btnBatchExcel.Enabled = false;

        Button[] buttons = { _btnLoad, _btnEditTitle, _btnSaveJson, _btnExportPdf, _btnExportExcel, _btnBatchPreview, _btnBatchPdf, _btnBatchExcel };
        for (int i = 0; i < buttons.Length; i++)
        {
            buttons[i].Location = new Point(S(14), S(52 + i * 40));
            buttons[i].Size = new Size(S(312), S(32));
        }

        _btnLoad.Click += async (_, __) => await LoadAndRenderAsync();
        _btnEditTitle.Click += async (_, __) => await EditTitleAndRenderAsync();
        _btnSaveJson.Click += OnSaveJson;
        _btnExportPdf.Click += OnExportPdf;
        _btnExportExcel.Click += OnExportExcel;
        _btnBatchPreview.Click += async (_, __) => await OnBatchPreviewAsync();
        _btnBatchPdf.Click += OnBatchPdf;
        _btnBatchExcel.Click += OnBatchExcel;

        var lblStatus = new Label
        {
            Text = "状态",
            Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold),
            Location = new Point(S(14), S(378)),
            AutoSize = true
        };
        _txtStatus.Location = new Point(S(14), S(398));
        _txtStatus.Size = new Size(S(312), S(306));
        _txtStatus.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
        _txtStatus.Multiline = true;
        _txtStatus.ReadOnly = true;
        _txtStatus.ScrollBars = ScrollBars.Vertical;
        _txtStatus.BackColor = Color.White;
        _txtStatus.Font = new Font("Consolas", 9.5f);

        left.Controls.Add(lblTitle);
        left.Controls.Add(lblHint);
        left.Controls.Add(_btnLoad);
        left.Controls.Add(_btnEditTitle);
        left.Controls.Add(_btnSaveJson);
        left.Controls.Add(_btnExportPdf);
        left.Controls.Add(_btnExportExcel);
        left.Controls.Add(_btnBatchPreview);
        left.Controls.Add(_btnBatchPdf);
        left.Controls.Add(_btnBatchExcel);
        left.Controls.Add(lblStatus);
        left.Controls.Add(_txtStatus);

        // ---- 右侧预览控件（自带工具栏）----
        _viewer.Dock = DockStyle.Fill;
        _viewer.BackColor = Color.FromArgb(80, 80, 80);

        Controls.Add(_viewer);
        Controls.Add(left);

        Load += async (_, __) => await LoadAndRenderAsync();
    }

    private static Button MakeButton(string text)
    {
        return new Button
        {
            Text = text,
            FlatStyle = FlatStyle.System
        };
    }

    // ==================== 按钮 1：加载 + 渲染 ====================
    private async Task LoadAndRenderAsync()
    {
        try
        {
            var templatePath = Path.Combine(AppContext.BaseDirectory, "Templates", "order-summary.rptx");
            Log($"加载模板: {templatePath}");

            _currentTemplate = _parser.ParseFile(templatePath);
            Log($"  解析成功: {_currentTemplate.Bands.Count} bands");

            var rendered = await _renderer.RenderAsync(_currentTemplate, SampleData());
            Log($"  渲染完成: {rendered.Pages.Count} 页");

            _viewer.SetReport(rendered);
            Log($"  ✓ 已显示预览（右侧工具栏可翻页/缩放/打印）");

            EnableButtons();
        }
        catch (Exception ex)
        {
            Log($"✗ 错误: {ex.Message}");
        }
    }

    // ==================== 按钮 2：替换标题 + 重新渲染 ====================
    private async Task EditTitleAndRenderAsync()
    {
        if (_currentTemplate == null) { Log("请先加载模板"); return; }

        try
        {
            var titleBand = _currentTemplate.Bands[0];
            if (titleBand.Elements[0] is TextElement textEl)
            {
                textEl.Text = $"订单汇总（{DateTime.Now:HH:mm:ss} 重新生成）";
                Log($"替换标题: {textEl.Text}");
            }
            else
            {
                Log($"✗ 第一个元素不是 TextElement: {titleBand.Elements[0].GetType().Name}");
                return;
            }

            var rendered = await _renderer.RenderAsync(_currentTemplate, SampleData());
            _viewer.SetReport(rendered);
            Log($"  ✓ 重新渲染: {rendered.Pages.Count} 页");
        }
        catch (Exception ex)
        {
            Log($"✗ 错误: {ex.Message}");
        }
    }

    // ==================== 按钮 3：保存模板为 JSON ====================
    private void OnSaveJson(object? sender, EventArgs e)
    {
        if (_currentTemplate == null) { Log("请先加载模板"); return; }

        try
        {
            string json = _parser.Serialize(_currentTemplate);
            var outPath = Path.Combine(AppContext.BaseDirectory, "exported-template.rptx");
            File.WriteAllText(outPath, json);
            Log($"✓ 已保存: {outPath}");
            Log($"  JSON 长度: {json.Length} 字符");

            var reparsed = _parser.Parse(json);
            Log($"  重新解析成功: {reparsed.Bands.Count} bands");
        }
        catch (Exception ex)
        {
            Log($"✗ 错误: {ex.Message}");
        }
    }

    // ==================== 按钮 4：导出 PDF ====================
    private void OnExportPdf(object? sender, EventArgs e)
    {
        if (_viewer.TotalPages == 0) { Log("请先加载并渲染模板"); return; }

        try
        {
            var dlg = new SaveFileDialog
            {
                Title = "导出 PDF",
                Filter = "PDF 文件 (*.pdf)|*.pdf",
                FileName = "order-summary.pdf",
                InitialDirectory = AppContext.BaseDirectory
            };
            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            var rendered = _renderer.RenderAsync(_currentTemplate!, SampleData()).Result;
            new PdfSharpExporter().ExportToFile(rendered, dlg.FileName);
            var fi = new FileInfo(dlg.FileName);
            Log($"✓ PDF 已导出: {fi.Name} ({fi.Length:N0} 字节)");
        }
        catch (Exception ex)
        {
            Log($"✗ PDF 导出失败: {ex.Message}");
        }
    }

    // ==================== 按钮 5：导出 Excel ====================
    private void OnExportExcel(object? sender, EventArgs e)
    {
        if (_viewer.TotalPages == 0) { Log("请先加载并渲染模板"); return; }

        try
        {
            var dlg = new SaveFileDialog
            {
                Title = "导出 Excel",
                Filter = "Excel 文件 (*.xlsx)|*.xlsx",
                FileName = "order-summary.xlsx",
                InitialDirectory = AppContext.BaseDirectory
            };
            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            var rendered = _renderer.RenderAsync(_currentTemplate!, SampleData()).Result;
            new ClosedXmlExporter().ExportToFile(rendered, dlg.FileName);
            var fi = new FileInfo(dlg.FileName);
            Log($"✓ Excel 已导出: {fi.Name} ({fi.Length:N0} 字节)");
        }
        catch (Exception ex)
        {
            Log($"✗ Excel 导出失败: {ex.Message}");
        }
    }

    private void EnableButtons()
    {
        _btnEditTitle.Enabled = true;
        _btnSaveJson.Enabled = true;
        _btnExportPdf.Enabled = true;
        _btnExportExcel.Enabled = true;
    }

    // ==================== 按钮 6：批量预览 (mail-merge) ====================
    private async Task OnBatchPreviewAsync()
    {
        if (_currentTemplate == null) { Log("请先加载模板（按钮 1）"); return; }

        try
        {
            using var dlg = new OpenFileDialog
            {
                Title = "选择批量数据 JSON（顶层数组 = 多份 payload）",
                Filter = "JSON 文件 (*.json)|*.json|所有文件 (*.*)|*.*",
                FileName = "batch-orders.json",
                InitialDirectory = Path.Combine(AppContext.BaseDirectory, "Templates")
            };
            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            var payloads = LoadBatchPayloads(File.ReadAllText(dlg.FileName));
            Log($"批量预览: {Path.GetFileName(dlg.FileName)}，{payloads.Count} 份数据");

            var docs = await _renderer.RenderBatchAsync(_currentTemplate, payloads);
            _viewer.SetReports(docs);
            _batchDocs = docs;
            Log($"  ✓ 已渲染 {docs.Count} 个文档（工具条 ‹ i/N › 切换），页数: {string.Join("/", docs.Select(d => d.Pages.Count))}");

            _btnBatchPdf.Enabled = true;
            _btnBatchExcel.Enabled = true;
        }
        catch (Exception ex)
        {
            Log($"✗ 批量预览失败: {ex.Message}");
        }
    }

    // ==================== 按钮 7/8：批量导出 PDF / Excel ====================
    private void OnBatchPdf(object? sender, EventArgs e)
    {
        if (_batchDocs == null || _batchDocs.Count == 0) { Log("请先执行批量预览（按钮 6）"); return; }

        try
        {
            using var dlg = new SaveFileDialog
            {
                Title = "批量导出 PDF（多文档顺序拼一份）",
                Filter = "PDF 文件 (*.pdf)|*.pdf",
                FileName = "order-summary-batch.pdf",
                InitialDirectory = AppContext.BaseDirectory
            };
            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            new PdfSharpExporter().ExportBatchToFile(_batchDocs, dlg.FileName);
            var fi = new FileInfo(dlg.FileName);
            Log($"✓ 批量 PDF 已导出: {fi.Name} ({_batchDocs.Count} 个文档, {fi.Length:N0} 字节)");
        }
        catch (Exception ex)
        {
            Log($"✗ 批量 PDF 导出失败: {ex.Message}");
        }
    }

    private void OnBatchExcel(object? sender, EventArgs e)
    {
        if (_batchDocs == null || _batchDocs.Count == 0) { Log("请先执行批量预览（按钮 6）"); return; }

        try
        {
            using var dlg = new SaveFileDialog
            {
                Title = "批量导出 Excel（每文档独立 sheet）",
                Filter = "Excel 文件 (*.xlsx)|*.xlsx",
                FileName = "order-summary-batch.xlsx",
                InitialDirectory = AppContext.BaseDirectory
            };
            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            new ClosedXmlExporter().ExportBatchToFile(_batchDocs, dlg.FileName);
            var fi = new FileInfo(dlg.FileName);
            Log($"✓ 批量 Excel 已导出: {fi.Name} ({_batchDocs.Count} 个文档, {fi.Length:N0} 字节)");
        }
        catch (Exception ex)
        {
            Log($"✗ 批量 Excel 导出失败: {ex.Message}");
        }
    }

    /// <summary>
    /// 批量 payload JSON（顶层数组，与 web 端 batchData 契约一致）→ 每份一个数据源字典。
    /// </summary>
    private static List<Dictionary<string, List<Dictionary<string, object>>>> LoadBatchPayloads(string json)
    {
        var root = Newtonsoft.Json.Linq.JToken.Parse(json);
        if (root is not Newtonsoft.Json.Linq.JArray arr)
            throw new InvalidDataException("批量数据 JSON 必须是顶层数组：[ {数据源:[行,...]}, ... ]");

        var payloads = new List<Dictionary<string, List<Dictionary<string, object>>>>();
        foreach (var item in arr)
        {
            if (item is not Newtonsoft.Json.Linq.JObject payload)
                throw new InvalidDataException("顶层数组的每个元素必须是数据源对象");

            var ds = new Dictionary<string, List<Dictionary<string, object>>>();
            foreach (var source in payload.Properties())
            {
                if (source.Value is not Newtonsoft.Json.Linq.JArray rows)
                    throw new InvalidDataException($"数据源 \"{source.Name}\" 必须是行数组");

                var list = new List<Dictionary<string, object>>();
                foreach (var row in rows)
                {
                    if (row is not Newtonsoft.Json.Linq.JObject r)
                        throw new InvalidDataException($"数据源 \"{source.Name}\" 的行必须是对象");

                    var d = new Dictionary<string, object>();
                    foreach (var kv in r.Properties())
                        d[kv.Name] = ToClrValue(kv.Value);
                    list.Add(d);
                }
                ds[source.Name] = list;
            }
            payloads.Add(ds);
        }
        return payloads;
    }

    private static object ToClrValue(Newtonsoft.Json.Linq.JToken token)
    {
        switch (token.Type)
        {
            case Newtonsoft.Json.Linq.JTokenType.Integer:
            case Newtonsoft.Json.Linq.JTokenType.Float:
                return token.ToObject<double>();
            case Newtonsoft.Json.Linq.JTokenType.Boolean:
                return token.ToObject<bool>();
            case Newtonsoft.Json.Linq.JTokenType.Null:
            case Newtonsoft.Json.Linq.JTokenType.Undefined:
                return "";
            default:
                return token.ToString();
        }
    }

    private static Dictionary<string, List<Dictionary<string, object>>> SampleData() =>
        new()
        {
            ["orders"] = new List<Dictionary<string, object>>
            {
                new() { ["id"] = "SO-001", ["customer"] = "Acme Corp",   ["total"] = 1990.00 },
                new() { ["id"] = "SO-002", ["customer"] = "Globex Inc",  ["total"] = 1497.50 },
                new() { ["id"] = "SO-003", ["customer"] = "Initech Ltd", ["total"] =  749.85 }
            }
        };

    private void Log(string msg)
    {
        if (_txtStatus.InvokeRequired)
        {
            _txtStatus.BeginInvoke(new Action(() => AppendLog(msg)));
        }
        else
        {
            AppendLog(msg);
        }
    }

    private void AppendLog(string msg)
    {
        _txtStatus.AppendText($"[{DateTime.Now:HH:mm:ss}] {msg}\r\n");
    }
}
