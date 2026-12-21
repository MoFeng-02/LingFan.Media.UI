using Avalonia;
using Avalonia.Media;
using LingFan.Media.Abstractions;

namespace LingFan.Media.UI.Avalonia.Tests;

// 判据：目标矩形来自核心 AspectRatioViewport.ComputeDestRect 的整数 DIP 语义，
// 期望值按比例手算（scale = min/max(dst/src)，宽高四舍五入取整且至少 1，居中用整数除法），
// 不复述宿主实现。
public class AspectRatioLayoutTests
{
    [Theory]
    [InlineData(Stretch.Fill, AspectRatioMode.Fill)]
    [InlineData(Stretch.Uniform, AspectRatioMode.Uniform)]
    [InlineData(Stretch.UniformToFill, AspectRatioMode.UniformToFill)]
    public void TryMapStretch_MapsSupportedModes(Stretch stretch, AspectRatioMode expected)
    {
        AspectRatioLayout.TryMapStretch(stretch, out AspectRatioMode mode).Should().BeTrue();
        mode.Should().Be(expected);
    }

    [Theory]
    [InlineData(Stretch.None)]
    [InlineData((Stretch)99)]
    public void TryMapStretch_UnsupportedModes_ReturnFalse(Stretch stretch)
    {
        AspectRatioLayout.TryMapStretch(stretch, out _).Should().BeFalse();
    }

    [Theory]
    [InlineData(800.4, 800)]
    [InlineData(800.5, 801)]
    [InlineData(801.5, 802)]
    [InlineData(600.0, 600)]
    [InlineData(0.0, 0)]
    [InlineData(-1.0, 0)]
    [InlineData(double.NaN, 0)]
    [InlineData(double.PositiveInfinity, 0)]
    [InlineData(1e12, int.MaxValue)]
    public void ToDip_RoundsHalfAwayFromZeroAndClampsNonPositive(double dip, int expected)
    {
        AspectRatioLayout.ToDip(dip).Should().Be(expected);
    }

    [Theory]
    // 横屏源进偏方目标：Uniform 上下留边，整像素居中。
    [InlineData(1920, 1080, 640, 480, AspectRatioMode.Uniform, 0, 60, 640, 360)]
    // 竖屏源进偏横目标：Uniform 左右留边。
    [InlineData(1080, 1920, 640, 480, AspectRatioMode.Uniform, 185, 0, 270, 480)]
    // UniformToFill 横向溢出：x 为负，裁中心。
    [InlineData(1920, 1080, 640, 480, AspectRatioMode.UniformToFill, -106, 0, 853, 480)]
    // Fill 拉伸铺满整目标。
    [InlineData(1920, 1080, 640, 480, AspectRatioMode.Fill, 0, 0, 640, 480)]
    // 奇数目标尺寸：Uniform 高 450.5625 四舍五入为 451，纵向居中 (601-451)/2 = 75。
    [InlineData(1920, 1080, 801, 601, AspectRatioMode.Uniform, 0, 75, 801, 451)]
    // 奇数目标尺寸：竖屏源宽 450.5625 四舍五入为 451，横向居中 (601-451)/2 = 75。
    [InlineData(1080, 1920, 601, 801, AspectRatioMode.Uniform, 75, 0, 451, 801)]
    // 奇数目标尺寸：UniformToFill 宽 1068.444 四舍五入为 1068，x = (801-1068)/2 = -133（向零截断）。
    [InlineData(1920, 1080, 801, 601, AspectRatioMode.UniformToFill, -133, 0, 1068, 601)]
    [InlineData(1920, 1080, 801, 601, AspectRatioMode.Fill, 0, 0, 801, 601)]
    // 极小目标：宽高下限为 1，Uniform 不溢出。
    [InlineData(1920, 1080, 1, 1, AspectRatioMode.Uniform, 0, 0, 1, 1)]
    // 极小目标：UniformToFill 宽 1.777 取 2，x = (1-2)/2 = 0（向零截断）。
    [InlineData(1920, 1080, 1, 1, AspectRatioMode.UniformToFill, 0, 0, 2, 1)]
    public void TryComputeDestRect_HandComputedCases(
        int srcW, int srcH, int dstW, int dstH, AspectRatioMode mode,
        int expectedX, int expectedY, int expectedWidth, int expectedHeight)
    {
        AspectRatioLayout.TryComputeDestRect(srcW, srcH, dstW, dstH, mode, out Rect rect).Should().BeTrue();
        rect.Should().Be(new Rect(expectedX, expectedY, expectedWidth, expectedHeight));
    }

    [Theory]
    [InlineData(0, 1080, 640, 480, AspectRatioMode.Uniform)]
    [InlineData(1920, 0, 640, 480, AspectRatioMode.Uniform)]
    [InlineData(-1, 1080, 640, 480, AspectRatioMode.Fill)]
    [InlineData(1920, 1080, 0, 480, AspectRatioMode.Uniform)]
    [InlineData(1920, 1080, 640, 0, AspectRatioMode.UniformToFill)]
    [InlineData(1920, 1080, -5, 480, AspectRatioMode.Uniform)]
    public void TryComputeDestRect_NonPositiveDimensions_ReturnFalseWithEmptyRect(
        int srcW, int srcH, int dstW, int dstH, AspectRatioMode mode)
    {
        AspectRatioLayout.TryComputeDestRect(srcW, srcH, dstW, dstH, mode, out Rect rect).Should().BeFalse();
        rect.Should().Be(default(Rect));
    }

    [Fact]
    public void Uniform_FitsWithinTargetAndIsCentered()
    {
        int[] sizes = { 1, 7, 360, 480, 720, 1080, 1920 };
        foreach (int srcW in sizes)
        foreach (int srcH in sizes)
        foreach (int dstW in new[] { 640, 1000, 1920 })
        foreach (int dstH in new[] { 480, 1000, 1080 })
        {
            AspectRatioLayout.TryComputeDestRect(srcW, srcH, dstW, dstH, AspectRatioMode.Uniform, out Rect rect)
                .Should().BeTrue();
            rect.Width.Should().BeLessThanOrEqualTo(dstW);
            rect.Height.Should().BeLessThanOrEqualTo(dstH);
            rect.X.Should().BeGreaterThanOrEqualTo(0);
            rect.Y.Should().BeGreaterThanOrEqualTo(0);
            rect.X.Should().Be((dstW - (int)rect.Width) / 2);
            rect.Y.Should().Be((dstH - (int)rect.Height) / 2);
        }
    }

    [Fact]
    public void UniformToFill_CoversTargetAndIsCentered()
    {
        int[] sizes = { 1, 7, 360, 480, 720, 1080, 1920 };
        foreach (int srcW in sizes)
        foreach (int srcH in sizes)
        foreach (int dstW in new[] { 640, 1000, 1920 })
        foreach (int dstH in new[] { 480, 1000, 1080 })
        {
            AspectRatioLayout.TryComputeDestRect(srcW, srcH, dstW, dstH, AspectRatioMode.UniformToFill, out Rect rect)
                .Should().BeTrue();
            rect.Width.Should().BeGreaterThanOrEqualTo(dstW);
            rect.Height.Should().BeGreaterThanOrEqualTo(dstH);
            rect.X.Should().Be((dstW - (int)rect.Width) / 2);
            rect.Y.Should().Be((dstH - (int)rect.Height) / 2);
        }
    }
}
