using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace ReportEngine.Viewer.WinForms;

/// <summary>
/// 代码绘制的线性图标（24×24 基准坐标，纯描边），与 WPF 侧 ReportIcons 视觉一致。
/// </summary>
internal static class ReportIcons
{
    public static Bitmap Create(string name, int size = 16, Color? color = null)
    {
        var bmp = new Bitmap(size, size);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);
        float s = size / 24f;
        using var pen = new Pen(color ?? Color.Black, 1.6f * s)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round,
        };

        void L(double x1, double y1, double x2, double y2) => g.DrawLine(pen, (float)(x1 * s), (float)(y1 * s), (float)(x2 * s), (float)(y2 * s));
        void R(double x, double y, double w, double h) => g.DrawRectangle(pen, (float)(x * s), (float)(y * s), (float)(w * s), (float)(h * s));
        void C(double x, double y, double r) => g.DrawEllipse(pen, (float)((x - r) * s), (float)((y - r) * s), (float)(2 * r * s), (float)(2 * r * s));

        switch (name)
        {
            case "prev":
                L(15, 6, 9, 12);
                L(9, 12, 15, 18);
                break;
            case "next":
                L(9, 6, 15, 12);
                L(15, 12, 9, 18);
                break;
            case "first-page":
                L(19, 4, 9, 12);
                L(9, 12, 19, 20);
                L(5, 5, 5, 19);
                break;
            case "last-page":
                L(5, 4, 15, 12);
                L(15, 12, 5, 20);
                L(19, 5, 19, 19);
                break;
            case "zoom-in":
                C(11, 11, 8);
                L(21, 21, 16.5, 16.5);
                L(11, 8, 11, 14);
                L(8, 11, 14, 11);
                break;
            case "zoom-out":
                C(11, 11, 8);
                L(21, 21, 16.5, 16.5);
                L(8, 11, 14, 11);
                break;
            case "fit-width":
                L(4, 4, 4, 20);
                L(20, 4, 20, 20);
                L(8, 12, 16, 12);
                L(11, 9, 8, 12);
                L(8, 12, 11, 15);
                L(13, 9, 16, 12);
                L(16, 12, 13, 15);
                break;
            case "print":
                R(6, 2, 12, 7);
                R(2, 7, 20, 9);
                R(6, 14, 12, 8);
                break;
            default:
                throw new ArgumentException($"未知图标: {name}", nameof(name));
        }

        return bmp;
    }
}
