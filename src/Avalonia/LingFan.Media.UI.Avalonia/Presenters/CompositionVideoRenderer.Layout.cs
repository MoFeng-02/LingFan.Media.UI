using Avalonia;
using Avalonia.Controls;
using Avalonia.Rendering.Composition;

namespace LingFan.Media.UI.Avalonia;

// CompositionVideoRenderer 的 Layout 职责段（部分类，由 CompositionVideoRenderer.cs 按职责拆分，编译期等价）。
// 字段与核心编排（ctor/Attach/Present/PresentUi/Dispose）在主文件；DirectComposition GPU 互操作导入与表面布局。
internal sealed partial class CompositionVideoRenderer
{
    private void OnControlSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        _controlSize = new Vector(e.NewSize.Width, e.NewSize.Height);
        UpdateSurfaceLayout();
    }

    private void OnStretchChanged()
    {
        if (_attachedVisual is Control control)
            _stretch = control.GetValue(VideoView.StretchProperty);
        UpdateSurfaceLayout();
    }

    /// <summary>
    /// 按 <see cref="VideoView.Stretch"/> 更新 <see cref="CompositionSurfaceVisual"/> 的尺寸与偏移。
    /// 目标矩形由 <see cref="AspectRatioLayout.ComputeSurfacePlacement"/> 转交核心宽高比数学计算，
    /// 本方法只把结果写入合成视觉。
    /// </summary>
    private void UpdateSurfaceLayout()
    {
        if (_surfaceVisual is null)
            return;

        AspectRatioLayout.ComputeSurfacePlacement(
            _frameSize.X, _frameSize.Y, _controlSize.X, _controlSize.Y, _stretch,
            out Vector size, out Vector3D offset);
        _surfaceVisual.Size = size;
        _surfaceVisual.Offset = offset;
    }
}
