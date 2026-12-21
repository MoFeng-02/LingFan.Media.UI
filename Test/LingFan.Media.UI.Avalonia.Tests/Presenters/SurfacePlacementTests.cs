using Avalonia;
using Avalonia.Media;

namespace LingFan.Media.UI.Avalonia.Tests;

// 判据：Composition 合成表面视觉的尺寸/偏移：Fill/Uniform/UniformToFill 走核心整数 DIP 矩形，
// None 保留原始帧尺寸居中，未定义拉伸值与缺尺寸场景按控件大小铺满。期望值按比例手算。
public class SurfacePlacementTests
{
    private static ((double X, double Y) Size, (double X, double Y, double Z) Offset) Place(
        double frameWidth, double frameHeight, double controlWidth, double controlHeight, Stretch stretch)
    {
        AspectRatioLayout.ComputeSurfacePlacement(
            frameWidth, frameHeight, controlWidth, controlHeight, stretch, out Vector size, out Vector3D offset);
        return ((size.X, size.Y), (offset.X, offset.Y, offset.Z));
    }

    [Fact]
    public void Uniform_CentersLetterboxedSurface()
    {
        var (size, offset) = Place(1920, 1080, 800, 600, Stretch.Uniform);

        size.Should().Be((800d, 450d));
        offset.Should().Be((0d, 75d, 0d));
    }

    [Fact]
    public void UniformToFill_CentersOverflowingSurface()
    {
        var (size, offset) = Place(1920, 1080, 800, 600, Stretch.UniformToFill);

        size.Should().Be((1067d, 600d));
        offset.Should().Be((-133d, 0d, 0d));
    }

    [Fact]
    public void Fill_UsesRoundedIntegerControlSize()
    {
        var (size, offset) = Place(1920, 1080, 800.6, 600.4, Stretch.Fill);

        size.Should().Be((801d, 600d));
        offset.Should().Be((0d, 0d, 0d));
    }

    [Fact]
    public void Uniform_FractionalControlSize_RoundsHalfAwayFromZero()
    {
        // 801.5 -> 802，601.5 -> 602；802x602 的 Uniform：scale = 802/1920，画面 802x451，y = (602-451)/2 = 75。
        var (size, offset) = Place(1920, 1080, 801.5, 601.5, Stretch.Uniform);

        size.Should().Be((802d, 451d));
        offset.Should().Be((0d, 75d, 0d));
    }

    [Fact]
    public void None_UsesNaturalFrameSizeCentered()
    {
        var (size, offset) = Place(640, 360, 800, 600, Stretch.None);

        size.Should().Be((640d, 360d));
        offset.Should().Be((80d, 120d, 0d));
    }

    [Fact]
    public void None_FractionalControlSize_CentersWithActualSize()
    {
        var (size, offset) = Place(640, 360, 801.5, 601.5, Stretch.None);

        size.Should().Be((640d, 360d));
        offset.Should().Be((80.75d, 120.75d, 0d));
    }

    [Fact]
    public void MissingFrameSize_FillsControl()
    {
        var (size, offset) = Place(0, 0, 800.5, 600.5, Stretch.Uniform);

        size.Should().Be((800.5d, 600.5d));
        offset.Should().Be((0d, 0d, 0d));
    }

    [Fact]
    public void MissingControlSize_FillsControl()
    {
        var (size, offset) = Place(1920, 1080, 0, 600, Stretch.Uniform);

        size.Should().Be((0d, 600d));
        offset.Should().Be((0d, 0d, 0d));
    }

    [Fact]
    public void UndefinedStretch_FillsControlWithActualSize()
    {
        var (size, offset) = Place(1920, 1080, 800.5, 600.5, (Stretch)99);

        size.Should().Be((800.5d, 600.5d));
        offset.Should().Be((0d, 0d, 0d));
    }
}
