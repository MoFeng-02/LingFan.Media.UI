using LingFan.Media.UI.Shared;

namespace LingFan.Media.UI.AwAUI;

/// <summary>
/// 软件 NV12 视频帧转 AwAUI 位图（CPU 回退路径）。
/// </summary>
/// <remarks>
/// <para>输入为交错 NV12（Y 平面 + UV 平面），输出为 RGBA8888 预乘等价位图（alpha 恒为 255）。
/// 像素转换委托 <see cref="SoftwareFrameConverter"/>：色域取 <c>sw.ColorInfo ?? frame.ColorInfo</c>，
/// 两者均为空或未指定时按 BT.601 Full；子采样色度按双线性上采样。
/// 像素写入目标位图后递增其内容版本，使 AwAUI 渲染后端的位图/纹理缓存失效。</para>
/// <para>纯托管计算、同步、无额外分配（像素直接写入目标位图非托管缓冲）。</para>
/// </remarks>
public static class Nv12FrameConverter
{
    /// <summary>把 NV12 软件视频帧转换并写入预分配的 RGBA8888 位图。</summary>
    /// <param name="frame">源视频帧（须为 <see cref="SoftwareFrameResource"/> 且格式为 NV12）。</param>
    /// <param name="destination">目标位图（尺寸须与帧一致，格式须为 RGBA8888）。</param>
    /// <returns>成功写入返回 <see langword="true"/>；格式/尺寸不匹配或数据不足返回 <see langword="false"/>（不修改位图内容）。</returns>
    public static bool TryConvert(VideoFrame frame, Bitmap destination)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(destination);

        if (frame.Resource is not SoftwareFrameResource sw || frame.Format != MediaPixelFormat.NV12)
            return false;

        int width = frame.Width;
        int height = frame.Height;
        if (width <= 0 || height <= 0
            || destination.Width != width || destination.Height != height
            || destination.Format != global::AwAUI.Graphics.PixelFormat.Rgba8888)
            return false;

        var buffer = new AwAuiBitmapPixelBuffer(destination);
        if (!SoftwareFrameConverter.TryConvert(sw, buffer, frame.ColorInfo))
            return false;

        destination.Invalidate();
        return true;
    }
}
