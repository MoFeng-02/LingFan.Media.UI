using Avalonia.Media;
using LingFan.Media.Abstractions;
using SkiaSharp;

namespace LingFan.Media.UI.Avalonia.Tests;

// 判据：GPU 直绘路径的目标矩形（DIP）只做「旋转后显示宽高 + 拉伸模式映射 + 控件尺寸取整」，
// 比例来自核心视口数学。期望值按手算比例与整数 DIP 取整规则独立给出。
public class SkiaGpuDestRectTests
{
    private static SharedGpuSurfaceDescriptor Surface(int width, int height, int rotationDegrees = 0)
        => new(IntPtr.Zero, SharedGpuHandleKind.D3D11TextureGlobalSharedHandle, width, height,
            SharedGpuSurfaceFormat.B8G8R8A8UNorm, 0, SharedGpuSyncMode.None, RotationDegrees: rotationDegrees);

    private static (float Left, float Top, float Right, float Bottom) Edges(SKRect rect)
        => (rect.Left, rect.Top, rect.Right, rect.Bottom);

    [Fact]
    public void Uniform_LandscapeIntoWideTarget_LeavesTopAndBottomBars()
    {
        SKRect dest = SkiaGpuVideoRenderer.ComputeDestRectCore(Surface(1920, 1080), 800, 600, Stretch.Uniform);

        // scale = min(800/1920, 600/1080) = 5/12；画面 800x450，y = (600-450)/2 = 75。
        Edges(dest).Should().Be((0f, 75f, 800f, 525f));
    }

    [Fact]
    public void UniformToFill_ReturnsCenteredOverflowingRect_CallerClipsToControl()
    {
        SKRect dest = SkiaGpuVideoRenderer.ComputeDestRectCore(Surface(1920, 1080), 800, 600, Stretch.UniformToFill);

        // cover = max(800/1920, 600/1080) = 5/9；宽 1066.67 取 1067，x = (800-1067)/2 = -133，右缘 934 超出控件。
        Edges(dest).Should().Be((-133f, 0f, 934f, 600f));
    }

    [Fact]
    public void Fill_CoversWholeTarget()
    {
        SKRect dest = SkiaGpuVideoRenderer.ComputeDestRectCore(Surface(1920, 1080), 800, 600, Stretch.Fill);

        Edges(dest).Should().Be((0f, 0f, 800f, 600f));
    }

    [Theory]
    [InlineData(90)]
    [InlineData(270)]
    [InlineData(-90)]
    [InlineData(450)]
    public void RotationQuarterTurn_FitsUsingSwappedDisplayDimensions(int rotationDegrees)
    {
        // 1920x1080 旋转 90/270 度后显示为 1080x1920；放进 600x800：
        // scale = min(600/1080, 800/1920) = 5/12；显示区 450x800，x = (600-450)/2 = 75。
        SKRect dest = SkiaGpuVideoRenderer.ComputeDestRectCore(
            Surface(1920, 1080, rotationDegrees), 600, 800, Stretch.Uniform);

        Edges(dest).Should().Be((75f, 0f, 525f, 800f));
    }

    [Fact]
    public void RotationHalfTurn_DoesNotSwapDimensions()
    {
        SKRect dest = SkiaGpuVideoRenderer.ComputeDestRectCore(Surface(1920, 1080, 180), 800, 600, Stretch.Uniform);

        Edges(dest).Should().Be((0f, 75f, 800f, 525f));
    }

    [Fact]
    public void UniformToFill_WithRotation_OverflowsVertically()
    {
        // 旋转 90 度后显示 1080x1920，放进 800x600：cover = max(800/1080, 600/1920) = 20/27；
        // 高 1920*20/27 = 1422.22 取 1422，y = (600-1422)/2 = -411，下缘 1011 超出控件。
        SKRect dest = SkiaGpuVideoRenderer.ComputeDestRectCore(
            Surface(1920, 1080, 90), 800, 600, Stretch.UniformToFill);

        Edges(dest).Should().Be((0f, -411f, 800f, 1011f));
    }

    [Fact]
    public void FractionalControlSize_RoundsHalfAwayFromZeroToIntegerDip()
    {
        // 800.6 -> 801，600.5 -> 601；801x601 的 Uniform：scale = 801/1920，画面 801x451，y = (601-451)/2 = 75。
        SKRect dest = SkiaGpuVideoRenderer.ComputeDestRectCore(Surface(1920, 1080), 800.6, 600.5, Stretch.Uniform);

        Edges(dest).Should().Be((0f, 75f, 801f, 526f));
    }

    [Fact]
    public void FractionalControlSize_Fill_UsesRoundedDipTarget()
    {
        // 800.4 -> 800，600.4 -> 600。
        SKRect dest = SkiaGpuVideoRenderer.ComputeDestRectCore(Surface(1920, 1080), 800.4, 600.4, Stretch.Fill);

        Edges(dest).Should().Be((0f, 0f, 800f, 600f));
    }

    [Theory]
    [InlineData(Stretch.None)]
    [InlineData((Stretch)99)]
    public void StretchNoneAndUndefined_FallBackToUniform(Stretch stretch)
    {
        // 该路径迁移前把 None 与未定义值按 Uniform 处理，迁移后保持同一映射。
        SKRect dest = SkiaGpuVideoRenderer.ComputeDestRectCore(Surface(1920, 1080), 800, 600, stretch);

        Edges(dest).Should().Be((0f, 75f, 800f, 525f));
    }

    [Theory]
    [InlineData(0, 1080, 800, 600)]
    [InlineData(1920, 0, 800, 600)]
    [InlineData(1920, 1080, 0, 600)]
    [InlineData(1920, 1080, 800, -1)]
    [InlineData(1920, 1080, double.NaN, 600)]
    public void NonPositiveOrInvalidDimensions_ReturnEmptyRect(
        int surfaceWidth, int surfaceHeight, double controlWidth, double controlHeight)
    {
        SKRect dest = SkiaGpuVideoRenderer.ComputeDestRectCore(
            Surface(surfaceWidth, surfaceHeight), controlWidth, controlHeight, Stretch.Uniform);

        Edges(dest).Should().Be((0f, 0f, 0f, 0f));
    }
}
