using Avalonia;
using Avalonia.Media.Imaging;

namespace LingFan.Media.UI.Avalonia;

// SkiaVideoPresenter 的插值职责段（部分类，由 SkiaVideoPresenter.cs 按职责拆分，编译期等价）。
// 字段与核心编排（ctor/Initialize/Present/Render/Clear/Resize/Dispose）在主文件；
// 目标矩形由 AspectRatioLayout 转交核心 AspectRatioViewport，这里只按结果挑选位图插值模式。
public sealed partial class SkiaVideoPresenter
{
    /// <summary>帧位图绘进 <paramref name="destRect"/> 后的**设备像素**缩放比
    /// （destRect 是 DIP，乘 <c>_scale</c> 才是设备像素）。1.0 表示 1:1 贴块，&lt;1 表示缩小。</summary>
    private double DeviceScaleRatio(Rect destRect)
        => _bitmapW > 0 && destRect.Width > 0 ? (destRect.Width * _scale) / (double)_bitmapW : 1.0;

    /// <summary>按设备缩放比挑选位图插值模式：
    /// 1:1（大于等于0.995）用 None（最近邻，1:1 时零误差且最快）；
    /// 轻中度缩小（大于等于0.5）用 LowQuality（双线性，足够且便宜）；
    /// 重度缩小（&lt;0.5）才用 HighQuality（三次插值）抑制摩尔纹与欠采样发糊。</summary>
    private BitmapInterpolationMode ChooseInterpolation(Rect destRect)
    {
        double ratio = DeviceScaleRatio(destRect);
        return ratio >= 0.995 ? BitmapInterpolationMode.None
             : ratio >= 0.5 ? BitmapInterpolationMode.LowQuality
             : BitmapInterpolationMode.HighQuality;
    }
}
