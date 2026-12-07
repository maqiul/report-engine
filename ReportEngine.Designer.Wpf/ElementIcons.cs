using ReportEngine.Core;

namespace ReportEngine.Designer.Wpf;

/// <summary>
/// 元素 / Band 图标名（对应 ReportEngine.Viewer.Wpf.ReportIcons 的线性图标）。
/// 从 MainWindow.cs 抽出，纯静态无副作用。
/// </summary>
internal static class ElementIcons
{
    public static string BandIcon(BandType t)
    {
        switch (t)
        {
            case BandType.Header: return "band-header";
            case BandType.Footer: return "band-footer";
            case BandType.Detail: return "band-detail";
            case BandType.ReportHeader: return "band-report";
            case BandType.ReportFooter: return "band-report";
            case BandType.GroupHeader: return "band-group";
            case BandType.GroupFooter: return "band-group";
            default: return "shape";
        }
    }

    public static string ElementIcon(ReportElement el)
    {
        switch (el)
        {
            case TextElement _: return "text";
            case LineElement _: return "line";
            case ImageElement _: return "image";
            case ShapeElement _: return "shape";
            case SubReportElement _: return "subreport";
            case BarcodeElement _: return "barcode";
            case TableElement _: return "table";
            case CrossTabElement _: return "crosstab";
            default: return "dot";
        }
    }
}
