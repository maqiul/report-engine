using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ReportIcons = ReportEngine.Viewer.Wpf.ReportIcons;

namespace ReportEngine.Designer.Wpf;

/// <summary>
/// 树节点标题构造：线性图标 + 文字，锁定元素追加锁图标。
/// </summary>
internal static class TreeHeaderFactory
{
    public static StackPanel MakeTreeHeader(string icon, string text, Brush brush, bool locked)
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        panel.Children.Add(ReportIcons.Create(icon, 14, brush));
        panel.Children.Add(new TextBlock { Text = text, Margin = new Thickness(4, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center });
        if (locked)
        {
            var lockIcon = ReportIcons.Create("lock", 12, brush);
            lockIcon.Margin = new Thickness(4, 0, 0, 0);
            panel.Children.Add(lockIcon);
        }
        return panel;
    }
}
