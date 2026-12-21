using LingFan.Media.UI.Shared;
using AwBitmap = AwAUI.Graphics.Bitmap;

namespace LingFan.Media.UI.AwAUI;

/// <summary>
/// 软件帧 → AwAUI 位图的 CPU 回退转换。
/// </summary>
/// <remarks>
/// <para>覆盖解码后端与软件解码交付的常见格式：BGRA32、RGBA32、RGB24、NV12、NV21、YUV420P、YUV422P、YUV444P。
/// 像素转换统一委托 <see cref="SoftwareFrameConverter"/>：色域取 <c>source.ColorInfo ?? frame.ColorInfo</c>，
/// 两者均为空或未指定时按 BT.601 Full；子采样色度按双线性上采样。</para>
/// <para>性能不是目标——软件回退慢可接受，功能优先。</para>
/// </remarks>
internal static class SoftwareFrameBitmapConverter
{
    /// <summary>把软件帧转换为 RGBA8888 位图；失败时不改动目标位图。</summary>
    /// <param name="frame">外层视频帧（尺寸与回退色域来源）。</param>
    /// <param name="source">软件帧资源。</param>
    /// <param name="destination">预分配的 RGBA8888 位图（尺寸须与帧一致）。</param>
    /// <returns>成功转换返回 <see langword="true"/>。</returns>
    public static bool TryConvert(VideoFrame frame, SoftwareFrameResource source, AwBitmap destination)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(destination);

        int width = frame.Width;
        int height = frame.Height;
        if (width <= 0 || height <= 0
            || destination.Width != width || destination.Height != height
            || destination.Format != global::AwAUI.Graphics.PixelFormat.Rgba8888)
        {
            return false;
        }

        var buffer = new AwAuiBitmapPixelBuffer(destination);
        if (!SoftwareFrameConverter.TryConvert(source, buffer, frame.ColorInfo))
            return false;

        destination.Invalidate();
        return true;
    }
}
