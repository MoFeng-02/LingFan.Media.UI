using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using LingFan.Media.Abstractions;

namespace LingFan.Media.UI.Avalonia;

// VideoView 的字幕叠加职责段：字幕层绘制与样式色解析。（部分类，按职责拆分，编译期等价）。
// 字幕帧的接收与重绘调度由 IVideoViewBinderHost.OnSubtitleReceived 钩子承担，见主文件。
public sealed partial class VideoView
{
    /// <summary>
    /// 渲染字幕叠加层。在视频帧之上、UI 控件之下（z-order 居中）。
    /// </summary>
    private void RenderSubtitle(DrawingContext drawingContext)
    {
        // 捕获引用一次，防止 TOCTOU 竞态（OnSubtitleReceived 可能从非 UI 线程置 null）
        var subtitle = _currentSubtitle;
        if (subtitle == null || string.IsNullOrEmpty(subtitle.Text))
            return;

        var style = subtitle.Style ?? new SubtitleStyle();
        var fontSize = style.FontSize ?? 18.0f * (float)(TopLevel.GetTopLevel(this)?.RenderScaling ?? 1.0);
        var fontFamily = style.FontFamily ?? "Segoe UI";
        var colorStr = style.Color ?? "#FFFFFFFF";

        var foreground = ParseColorBrush(colorStr, Colors.White);

        var typeface = new Typeface(fontFamily, FontStyle.Normal, FontWeight.Normal);

        var formattedText = new FormattedText(
            subtitle.Text,
            System.Globalization.CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            typeface,
            fontSize,
            foreground);

        var textWidth = formattedText.Width;
        var textHeight = formattedText.Height;
        var controlWidth = Bounds.Width;
        var controlHeight = Bounds.Height;
        var margin = 10.0;

        // 水平对齐
        double x = style.Alignment switch
        {
            SubtitleAlignment.Left => margin,
            SubtitleAlignment.Right => controlWidth - textWidth - margin,
            _ => (controlWidth - textWidth) / 2.0
        };

        // 垂直定位
        double y = style.Position switch
        {
            SubtitlePosition.Top => margin,
            SubtitlePosition.Center => (controlHeight - textHeight) / 2.0,
            _ => controlHeight - textHeight - margin
        };

        // 背景半透明矩形（增强可读性）
        var bgRect = new Rect(x - 4, y - 2, textWidth + 8, textHeight + 4);
        var bgBrush = ParseColorBrush(style.BackgroundColor ?? "#80000000", Colors.Transparent);
        drawingContext.DrawRectangle(bgBrush, null, bgRect, 3, 3);

        drawingContext.DrawText(formattedText, new Point(x, y));
    }

    private static IBrush ParseColorBrush(string hex, Color fallback)
    {
        try
        {
            return new SolidColorBrush(Color.Parse(hex));
        }
        catch
        {
            return new SolidColorBrush(fallback);
        }
    }
}
