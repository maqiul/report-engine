using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ReportEngine.Viewer.Wpf;

/// <summary>
/// 代码绘制的线性图标集（24×24 基准坐标，纯描边）。
/// 供预览控件与设计器工具栏/工具箱/树节点复用，避免依赖 emoji 字形。
/// </summary>
public static class ReportIcons
{
    private sealed class IconDef
    {
        public IconDef(string data, string? dashed = null)
        {
            Data = data;
            Dashed = dashed;
        }

        public string Data { get; }
        public string? Dashed { get; }
    }

    private static readonly Dictionary<string, IconDef> Defs = new(StringComparer.OrdinalIgnoreCase)
    {
        // 文件
        ["new"] = new("M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z M14 2v6h6 M12 18v-6 M9 15h6"),
        ["open"] = new("M22 19a2 2 0 0 1-2 2H4a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h5l2 3h9a2 2 0 0 1 2 2z"),
        ["save"] = new("M19 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h11l5 5v11a2 2 0 0 1-2 2z M17 21v-8H7v8 M7 3v5h8"),
        ["page-setup"] = new("M4 21v-7 M4 10V3 M12 21v-9 M12 8V3 M20 21v-5 M20 12V3 M1 14h6 M9 8h6 M17 16h6"),
        ["pdf"] = new("M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z M14 2v6h6 M16 13H8 M16 17H8 M10 9H8"),
        ["excel"] = new("M3 3h18v18H3z M3 9h18 M3 15h18 M9 3v18 M15 3v18"),
        ["subreport"] = new("M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z M14 2v6h6 M9 13h6"),

        // 编辑
        ["undo"] = new("M3 7v6h6 M21 17a9 9 0 0 0-9-9 9 9 0 0 0-6 2.3L3 13"),
        ["redo"] = new("M21 7v6h-6 M3 17a9 9 0 0 1 9-9 9 9 0 0 1 6 2.3l3 2.7"),
        ["cut"] = new("M9 6a3 3 0 1 1-6 0a3 3 0 0 1 6 0z M9 18a3 3 0 1 1-6 0a3 3 0 0 1 6 0z M20 4L8.12 15.88 M14.47 14.48L20 20 M8.12 8.12L12 12"),
        ["copy"] = new("M9 9h10a2 2 0 0 1 2 2v10a2 2 0 0 1-2 2H9a2 2 0 0 1-2-2V11a2 2 0 0 1 2-2z M5 15H4a2 2 0 0 1-2-2V3a2 2 0 0 1 2-2h10a2 2 0 0 1 2 2v1"),
        ["paste"] = new("M16 4h2a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2V6a2 2 0 0 1 2-2h2 M9 2h6a1 1 0 0 1 1 1v2a1 1 0 0 1-1 1H9a1 1 0 0 1-1-1V3a1 1 0 0 1 1-1z"),
        ["delete"] = new("M3 6h18 M19 6v14a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2V6 M8 6V4a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v2 M10 11v6 M14 11v6"),
        ["edit"] = new("M12 20h9 M16.5 3.5a2.12 2.12 0 0 1 3 3L7 19l-4 1 1-4L16.5 3.5z"),
        ["format-painter"] = new("M5 3h10a1 1 0 0 1 1 1v3a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1V4a1 1 0 0 1 1-1z M16 5h2a2 2 0 0 1 2 2v2a2 2 0 0 1-2 2h-6v3 M9 14v7"),

        // 导航 / 缩放
        ["first-page"] = new("M19 20L9 12l10-8 M5 19V5"),
        ["prev"] = new("M15 18l-6-6 6-6"),
        ["next"] = new("M9 18l6-6-6-6"),
        ["last-page"] = new("M5 4l10 8-10 8 M19 5v14"),
        ["zoom-in"] = new("M11 19a8 8 0 1 0 0-16a8 8 0 0 0 0 16z M21 21l-4.35-4.35 M11 8v6 M8 11h6"),
        ["zoom-out"] = new("M11 19a8 8 0 1 0 0-16a8 8 0 0 0 0 16z M21 21l-4.35-4.35 M8 11h6"),
        ["fit-width"] = new("M4 4v16 M20 4v16 M8 12h8 M11 9l-3 3 3 3 M13 9l3 3-3 3"),
        ["print"] = new("M6 9V2h12v7 M6 18H4a2 2 0 0 1-2-2v-5a2 2 0 0 1 2-2h16a2 2 0 0 1 2 2v5a2 2 0 0 1-2 2h-2 M6 14h12v8H6z"),

        // 对齐 / 尺寸 / 层级
        ["align-left"] = new("M17 10H3 M21 6H3 M21 14H3 M17 18H3"),
        ["align-right"] = new("M21 10H7 M21 6H3 M21 14H3 M21 18H7"),
        ["align-center"] = new("M18 10H6 M21 6H3 M21 14H3 M18 18H6"),
        ["align-top"] = new("M3 4h18 M8 20V8 M12 20V12 M16 20V8"),
        ["align-bottom"] = new("M3 20h18 M8 4v12 M12 4v8 M16 4v12"),
        ["align-hcenter"] = new("M12 2v20 M5 8h14 M7 16h10"),
        ["align-vcenter"] = new("M2 12h20 M8 5v14 M16 7v10"),
        ["same-width"] = new("M4 6v12 M20 6v12 M8 12h8 M11 9l-3 3 3 3 M13 9l3 3-3 3"),
        ["same-height"] = new("M6 4h12 M6 20h12 M12 8v8 M9 11l3-3 3 3 M9 13l3 3 3-3"),
        ["bring-front"] = new("M3 3h18v18H3z M12 17V7 M8 11l4-4 4 4"),
        ["send-back"] = new("M3 3h18v18H3z M12 7v10 M8 13l4 4 4-4"),
        ["group"] = new("M3 3h18v18H3z M7 7h4v4H7z M13 13h4v4h-4z"),
        ["ungroup"] = new("M7 7h4v4H7z M13 13h4v4h-4z", "M3 3h18v18H3z"),
        ["lock"] = new("M5 11h14v10H5z M8 11V7a4 4 0 0 1 8 0v4"),
        ["unlock"] = new("M5 11h14v10H5z M8 11V7a4 4 0 0 1 7.9-1"),

        // 元素 / 区域
        ["text"] = new("M4 7V4h16v3 M9 20h6 M12 4v16"),
        ["field"] = new("M3 5h18v14H3z M7 9h4 M7 13h10"),
        ["summary"] = new("M18 6V4H6l6 8-6 8h12v-2"),
        ["sysvar"] = new("M12 8a4 4 0 1 0 0 8a4 4 0 0 0 0-8z M16 8v5a2 2 0 0 0 4 0v-1a8 8 0 1 0-3 6.2"),
        ["line"] = new("M4 20L20 4"),
        ["shape"] = new("M4 4h16v16H4z"),
        ["image"] = new("M3 3h18v18H3z M8.5 10a1.5 1.5 0 1 0 0-3a1.5 1.5 0 0 0 0 3z M21 15l-5-5L5 21"),
        ["barcode"] = new("M3 5v14 M7 5v14 M10 5v14 M14 5v14 M18 5v14 M21 5v14"),
        ["table"] = new("M3 3h18v18H3z M3 9h18 M3 15h18 M9 3v18"),
        ["crosstab"] = new("M3 3h18v18H3z M3 9h18 M9 3v18"),
        ["chart"] = new("M3 3v18h18 M7 16v-5 M12 16V7 M17 16v-8"),
        ["dot"] = new("M12 12m-4 0a4 4 0 1 0 8 0a4 4 0 1 0-8 0"),
        ["band-header"] = new("M3 3h18v18H3z M3 8h18"),
        ["band-detail"] = new("M3 3h18v18H3z M3 12h18"),
        ["band-footer"] = new("M3 3h18v18H3z M3 16h18"),
        ["band-group"] = new("M3 4h18v16H3z M3 9h18 M8 14h8"),
        ["band-report"] = new("M3 3h18v18H3z M7 8h10 M7 12h10 M7 16h6"),

        // 面板小图标
        ["properties"] = new("M8 6h13 M8 12h13 M8 18h13 M3 6h.01 M3 12h.01 M3 18h.01"),
        ["events"] = new("M13 2L3 14h9l-1 8 10-12h-9l1-8z"),
        ["category"] = new("M4 6h16 M4 12h16 M4 18h10"),
        ["sort"] = new("M7 4v16 M3 8l4-4 4 4 M17 20V4 M13 16l4 4 4-4"),
        ["reset"] = new("M1 4v6h6 M3.51 15a9 9 0 1 0 2.13-9.36L1 10"),
        ["check"] = new("M20 6L9 17l-5-5"),
        ["swap"] = new("M17 2l4 4-4 4 M3 11V9a4 4 0 0 1 4-4h14 M7 22l-4-4 4-4 M21 13v2a4 4 0 0 1-4 4H3"),
    };

    public static bool Has(string name) => Defs.ContainsKey(name);

    /// <summary>生成单个图标（描边线性图标，默认 16px）。</summary>
    public static FrameworkElement Create(string name, double size = 16, Brush? stroke = null, double strokeThickness = 1.6)
    {
        if (!Defs.TryGetValue(name, out var def))
            throw new ArgumentException($"未知图标: {name}", nameof(name));

        var brush = stroke ?? Brushes.Black;
        var main = MakePath(def.Data, brush, strokeThickness);
        if (def.Dashed == null)
        {
            main.Width = size;
            main.Height = size;
            main.VerticalAlignment = VerticalAlignment.Center;
            return main;
        }

        var dashed = MakePath(def.Dashed, brush, strokeThickness);
        dashed.StrokeDashArray = new DoubleCollection { 3, 2.5 };
        dashed.Width = size;
        dashed.Height = size;
        var host = new Canvas { Width = size, Height = size, VerticalAlignment = VerticalAlignment.Center };
        host.Children.Add(main);
        host.Children.Add(dashed);
        return host;
    }

    /// <summary>图标 + 文字的横向组合（工具栏/工具箱按钮内容）。</summary>
    public static StackPanel WithText(string name, string text, double size = 16, Brush? stroke = null, double fontSize = 12)
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        panel.Children.Add(Create(name, size, stroke));
        panel.Children.Add(new TextBlock
        {
            Text = text,
            FontSize = fontSize,
            Margin = new Thickness(4, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
        });
        return panel;
    }

    private static Path MakePath(string data, Brush stroke, double thickness)
    {
        return new Path
        {
            Data = Geometry.Parse(data),
            Stroke = stroke,
            StrokeThickness = thickness,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            Fill = Brushes.Transparent,
            Stretch = Stretch.Uniform,
            SnapsToDevicePixels = true,
        };
    }
}
