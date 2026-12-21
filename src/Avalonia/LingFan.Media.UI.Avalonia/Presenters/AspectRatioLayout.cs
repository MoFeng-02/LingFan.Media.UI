using System;
using Avalonia;
using Avalonia.Media;
using LingFan.Media.Abstractions;
using LingFan.Media.Renderers.Shared.Viewport;

namespace LingFan.Media.UI.Avalonia;

/// <summary>
/// 宿主尺寸到宽高比目标矩形的转换层：只把 Avalonia 的拉伸模式与 DIP 尺寸交给核心
/// <see cref="AspectRatioViewport.ComputeDestRect"/>，再把整数 DIP 结果转成宿主矩形类型。
/// 比例公式只存在于核心，本类不保留第二份。
/// </summary>
internal static class AspectRatioLayout
{
    /// <summary>把 Avalonia 拉伸模式映射为核心的宽高比模式。</summary>
    /// <param name="stretch">Avalonia 的拉伸模式。</param>
    /// <param name="mode">映射得到的核心模式；<paramref name="stretch"/> 为 <see cref="Stretch.None"/> 或未定义值时无意义。</param>
    /// <returns>
    /// <see langword="true"/> 表示 <paramref name="stretch"/> 是三种等比缩放模式之一；
    /// <see langword="false"/> 表示调用方按自身语义处理（原始尺寸或历史默认值）。
    /// </returns>
    public static bool TryMapStretch(Stretch stretch, out AspectRatioMode mode)
    {
        switch (stretch)
        {
            case Stretch.Fill:
                mode = AspectRatioMode.Fill;
                return true;
            case Stretch.Uniform:
                mode = AspectRatioMode.Uniform;
                return true;
            case Stretch.UniformToFill:
                mode = AspectRatioMode.UniformToFill;
                return true;
            default:
                mode = AspectRatioMode.Uniform;
                return false;
        }
    }

    /// <summary>把 DIP 长度取整为整数 DIP，供只接受整数尺寸的核心视口函数使用。</summary>
    /// <param name="dip">DIP 长度（可为小数）。</param>
    /// <returns>
    /// 四舍五入后的整数 DIP；非正、NaN 或无穷大返回 0，超出整数范围时钳到 <see cref="int.MaxValue"/>。
    /// </returns>
    public static int ToDip(double dip)
    {
        if (!double.IsFinite(dip) || dip <= 0)
            return 0;
        return dip >= int.MaxValue ? int.MaxValue : (int)Math.Round(dip, MidpointRounding.AwayFromZero);
    }

    /// <summary>按核心宽高比数学计算目标矩形（整数 DIP）。</summary>
    /// <param name="sourceWidth">源宽（整数 DIP）。</param>
    /// <param name="sourceHeight">源高（整数 DIP）。</param>
    /// <param name="targetWidth">目标区宽（整数 DIP）。</param>
    /// <param name="targetHeight">目标区高（整数 DIP）。</param>
    /// <param name="mode">宽高比模式。</param>
    /// <param name="destRect">计算得到的目标矩形；任一边长非正时为默认空矩形。</param>
    /// <returns>源与目标尺寸都为正时返回 <see langword="true"/>；否则返回 <see langword="false"/>，调用方不绘制。</returns>
    public static bool TryComputeDestRect(
        int sourceWidth, int sourceHeight, int targetWidth, int targetHeight, AspectRatioMode mode, out Rect destRect)
    {
        if (sourceWidth <= 0 || sourceHeight <= 0 || targetWidth <= 0 || targetHeight <= 0)
        {
            destRect = default;
            return false;
        }

        AspectRatioViewport.ComputeDestRect(sourceWidth, sourceHeight, targetWidth, targetHeight, mode,
            out int x, out int y, out int width, out int height);
        destRect = new Rect(x, y, width, height);
        return true;
    }

    /// <summary>按核心宽高比数学计算合成表面视觉的尺寸与偏移（DIP）。</summary>
    /// <param name="frameWidth">帧宽（DIP）。</param>
    /// <param name="frameHeight">帧高（DIP）。</param>
    /// <param name="controlWidth">控件宽（DIP，可为小数）。</param>
    /// <param name="controlHeight">控件高（DIP，可为小数）。</param>
    /// <param name="stretch">Avalonia 的拉伸模式。</param>
    /// <param name="size">表面视觉尺寸；<see cref="Stretch.None"/> 时为原始帧尺寸。</param>
    /// <param name="offset">表面视觉相对控件左上角的偏移。</param>
    public static void ComputeSurfacePlacement(
        double frameWidth, double frameHeight, double controlWidth, double controlHeight, Stretch stretch,
        out Vector size, out Vector3D offset)
    {
        if (frameWidth <= 0 || frameHeight <= 0 || controlWidth <= 0 || controlHeight <= 0)
        {
            // 尚未拿到帧尺寸或控件尚未布局：先按控件大小铺满，避免 0 尺寸不可见。
            size = new Vector(controlWidth, controlHeight);
            offset = default;
            return;
        }

        if (stretch == Stretch.None)
        {
            // 原始尺寸不参与等比缩放，直接居中。
            size = new Vector(frameWidth, frameHeight);
            offset = new Vector3D((controlWidth - frameWidth) / 2.0, (controlHeight - frameHeight) / 2.0, 0);
            return;
        }

        if (TryMapStretch(stretch, out AspectRatioMode mode)
            && TryComputeDestRect(ToDip(frameWidth), ToDip(frameHeight), ToDip(controlWidth), ToDip(controlHeight),
                mode, out Rect rect))
        {
            size = new Vector(rect.Width, rect.Height);
            offset = new Vector3D(rect.X, rect.Y, 0);
            return;
        }

        // 未定义的拉伸值：与迁移前一致，按控件大小铺满。
        size = new Vector(controlWidth, controlHeight);
        offset = default;
    }
}
