using LingFan.Media.Abstractions;

namespace LingFan.Media.UI.Shared.Tests;

// 色彩矩阵判据：期望值按标准公式独立手算（满范围 R=Y+Kr·Cr、G=Y−KgU·Cb−KgV·Cr、B=Y+Kb·Cb；
// 有限范围亮度 (Y−16)×255/219、色度系数为满范围×255/224），不复述实现。
// 每个 (标准, 范围) 覆盖黑电平、中间灰、饱和白、红/蓝极端色度、G 通道负值钳位与红色钳位。
public class ColorMatrixTests
{
    private static byte[] UniformNv12(byte y, byte u, byte v) => [y, y, y, y, u, v];

    public static IEnumerable<object[]> MatrixVectors()
    {
        // 标准, 范围, Y, U, V, 期望 R, G, B
        // BT.601 Full
        yield return new object[] { ColorStandard.Bt601, ColorRange.Full, (byte)0, (byte)128, (byte)128, (byte)0, (byte)0, (byte)0 };
        yield return new object[] { ColorStandard.Bt601, ColorRange.Full, (byte)128, (byte)128, (byte)128, (byte)128, (byte)128, (byte)128 };
        yield return new object[] { ColorStandard.Bt601, ColorRange.Full, (byte)255, (byte)128, (byte)128, (byte)255, (byte)255, (byte)255 };
        yield return new object[] { ColorStandard.Bt601, ColorRange.Full, (byte)128, (byte)128, (byte)240, (byte)255, (byte)48, (byte)128 };
        yield return new object[] { ColorStandard.Bt601, ColorRange.Full, (byte)128, (byte)240, (byte)128, (byte)128, (byte)89, (byte)255 };
        yield return new object[] { ColorStandard.Bt601, ColorRange.Full, (byte)16, (byte)240, (byte)240, (byte)173, (byte)0, (byte)214 };
        yield return new object[] { ColorStandard.Bt601, ColorRange.Full, (byte)255, (byte)128, (byte)240, (byte)255, (byte)175, (byte)255 };

        // BT.601 Limited
        yield return new object[] { ColorStandard.Bt601, ColorRange.Limited, (byte)16, (byte)128, (byte)128, (byte)0, (byte)0, (byte)0 };
        yield return new object[] { ColorStandard.Bt601, ColorRange.Limited, (byte)126, (byte)128, (byte)128, (byte)128, (byte)128, (byte)128 };
        yield return new object[] { ColorStandard.Bt601, ColorRange.Limited, (byte)235, (byte)128, (byte)128, (byte)255, (byte)255, (byte)255 };
        yield return new object[] { ColorStandard.Bt601, ColorRange.Limited, (byte)128, (byte)128, (byte)240, (byte)255, (byte)39, (byte)130 };
        yield return new object[] { ColorStandard.Bt601, ColorRange.Limited, (byte)128, (byte)240, (byte)128, (byte)130, (byte)87, (byte)255 };
        yield return new object[] { ColorStandard.Bt601, ColorRange.Limited, (byte)16, (byte)240, (byte)240, (byte)179, (byte)0, (byte)226 };
        yield return new object[] { ColorStandard.Bt601, ColorRange.Limited, (byte)235, (byte)128, (byte)240, (byte)255, (byte)164, (byte)255 };

        // BT.709 Full
        yield return new object[] { ColorStandard.Bt709, ColorRange.Full, (byte)0, (byte)128, (byte)128, (byte)0, (byte)0, (byte)0 };
        yield return new object[] { ColorStandard.Bt709, ColorRange.Full, (byte)128, (byte)128, (byte)128, (byte)128, (byte)128, (byte)128 };
        yield return new object[] { ColorStandard.Bt709, ColorRange.Full, (byte)255, (byte)128, (byte)128, (byte)255, (byte)255, (byte)255 };
        yield return new object[] { ColorStandard.Bt709, ColorRange.Full, (byte)128, (byte)128, (byte)240, (byte)255, (byte)76, (byte)128 };
        yield return new object[] { ColorStandard.Bt709, ColorRange.Full, (byte)128, (byte)240, (byte)128, (byte)128, (byte)107, (byte)255 };
        yield return new object[] { ColorStandard.Bt709, ColorRange.Full, (byte)16, (byte)240, (byte)240, (byte)192, (byte)0, (byte)224 };
        yield return new object[] { ColorStandard.Bt709, ColorRange.Full, (byte)255, (byte)128, (byte)240, (byte)255, (byte)203, (byte)255 };

        // BT.709 Limited
        yield return new object[] { ColorStandard.Bt709, ColorRange.Limited, (byte)16, (byte)128, (byte)128, (byte)0, (byte)0, (byte)0 };
        yield return new object[] { ColorStandard.Bt709, ColorRange.Limited, (byte)126, (byte)128, (byte)128, (byte)128, (byte)128, (byte)128 };
        yield return new object[] { ColorStandard.Bt709, ColorRange.Limited, (byte)235, (byte)128, (byte)128, (byte)255, (byte)255, (byte)255 };
        yield return new object[] { ColorStandard.Bt709, ColorRange.Limited, (byte)128, (byte)128, (byte)240, (byte)255, (byte)71, (byte)130 };
        yield return new object[] { ColorStandard.Bt709, ColorRange.Limited, (byte)128, (byte)240, (byte)128, (byte)130, (byte)107, (byte)255 };
        yield return new object[] { ColorStandard.Bt709, ColorRange.Limited, (byte)16, (byte)240, (byte)240, (byte)201, (byte)0, (byte)237 };
        yield return new object[] { ColorStandard.Bt709, ColorRange.Limited, (byte)235, (byte)128, (byte)240, (byte)255, (byte)195, (byte)255 };

        // BT.2020 Full
        yield return new object[] { ColorStandard.Bt2020, ColorRange.Full, (byte)0, (byte)128, (byte)128, (byte)0, (byte)0, (byte)0 };
        yield return new object[] { ColorStandard.Bt2020, ColorRange.Full, (byte)128, (byte)128, (byte)128, (byte)128, (byte)128, (byte)128 };
        yield return new object[] { ColorStandard.Bt2020, ColorRange.Full, (byte)255, (byte)128, (byte)128, (byte)255, (byte)255, (byte)255 };
        yield return new object[] { ColorStandard.Bt2020, ColorRange.Full, (byte)128, (byte)128, (byte)240, (byte)255, (byte)64, (byte)128 };
        yield return new object[] { ColorStandard.Bt2020, ColorRange.Full, (byte)128, (byte)240, (byte)128, (byte)128, (byte)110, (byte)255 };
        yield return new object[] { ColorStandard.Bt2020, ColorRange.Full, (byte)16, (byte)240, (byte)240, (byte)181, (byte)0, (byte)227 };
        yield return new object[] { ColorStandard.Bt2020, ColorRange.Full, (byte)255, (byte)128, (byte)240, (byte)255, (byte)191, (byte)255 };

        // BT.2020 Limited
        yield return new object[] { ColorStandard.Bt2020, ColorRange.Limited, (byte)16, (byte)128, (byte)128, (byte)0, (byte)0, (byte)0 };
        yield return new object[] { ColorStandard.Bt2020, ColorRange.Limited, (byte)126, (byte)128, (byte)128, (byte)128, (byte)128, (byte)128 };
        yield return new object[] { ColorStandard.Bt2020, ColorRange.Limited, (byte)235, (byte)128, (byte)128, (byte)255, (byte)255, (byte)255 };
        yield return new object[] { ColorStandard.Bt2020, ColorRange.Limited, (byte)128, (byte)128, (byte)240, (byte)255, (byte)58, (byte)130 };
        yield return new object[] { ColorStandard.Bt2020, ColorRange.Limited, (byte)128, (byte)240, (byte)128, (byte)130, (byte)109, (byte)255 };
        yield return new object[] { ColorStandard.Bt2020, ColorRange.Limited, (byte)16, (byte)240, (byte)240, (byte)188, (byte)0, (byte)240 };
        yield return new object[] { ColorStandard.Bt2020, ColorRange.Limited, (byte)235, (byte)128, (byte)240, (byte)255, (byte)182, (byte)255 };
    }

    [Theory]
    [MemberData(nameof(MatrixVectors))]
    public void TryConvert_Nv12Uniform_AllStandardsAndRanges_MatchStandardMatrix(
        ColorStandard standard, ColorRange range, byte y, byte u, byte v, byte r, byte g, byte b)
    {
        using var source = FrameTestKit.Frame(2, 2, PixelFormat.NV12, UniformNv12(y, u, v),
            colorInfo: new VideoColorInfo(standard, range, ColorTransfer.Unspecified));

        byte[] output = FrameTestKit.Convert(source);

        for (int i = 0; i < 4; i++)
            FrameTestKit.Pixel(output, 2, i % 2, i / 2).Should().Be((r, g, b, (byte)255));
    }

    [Fact]
    public void TryConvert_UnspecifiedColorInfo_UsesBt601Full()
    {
        // Y=16 在 Full 范围输出 16；若误按 Limited 会得到 0。
        using var source = FrameTestKit.Frame(2, 2, PixelFormat.NV12, UniformNv12(16, 128, 128));

        byte[] output = FrameTestKit.Convert(source);

        FrameTestKit.Pixel(output, 2, 0, 0).Should().Be(((byte)16, (byte)16, (byte)16, (byte)255));
    }

    [Fact]
    public void TryConvert_IsSpecifiedFalse_WithTransferOnly_UsesBt601Full()
    {
        var info = new VideoColorInfo(ColorStandard.Unspecified, ColorRange.Unspecified, ColorTransfer.St2084);
        info.IsSpecified.Should().BeFalse();
        using var source = FrameTestKit.Frame(2, 2, PixelFormat.NV12, UniformNv12(16, 128, 128), colorInfo: info);

        byte[] output = FrameTestKit.Convert(source);

        FrameTestKit.Pixel(output, 2, 0, 0).Should().Be(((byte)16, (byte)16, (byte)16, (byte)255));
    }

    [Theory]
    [InlineData(ColorStandard.Bt601, ColorRange.Full)]
    [InlineData(ColorStandard.Bt601, ColorRange.Limited)]
    [InlineData(ColorStandard.Bt709, ColorRange.Full)]
    [InlineData(ColorStandard.Bt709, ColorRange.Limited)]
    [InlineData(ColorStandard.Bt2020, ColorRange.Full)]
    [InlineData(ColorStandard.Bt2020, ColorRange.Limited)]
    public void TryConvert_Transfer_DoesNotChangeOutput(ColorStandard standard, ColorRange range)
    {
        byte[] baseline = FrameTestKit.Convert(UniformFrame(standard, range, ColorTransfer.Unspecified));
        byte[] pq = FrameTestKit.Convert(UniformFrame(standard, range, ColorTransfer.St2084));
        byte[] hlg = FrameTestKit.Convert(UniformFrame(standard, range, ColorTransfer.Hlg));

        pq.Should().Equal(baseline);
        hlg.Should().Equal(baseline);
    }

    [Fact]
    public void TryConvert_PartialStandardUnspecifiedRangeLimited_UsesBt601Limited()
    {
        var info = new VideoColorInfo(ColorStandard.Unspecified, ColorRange.Limited, ColorTransfer.Unspecified);
        using var source = FrameTestKit.Frame(2, 2, PixelFormat.NV12, UniformNv12(16, 128, 128), colorInfo: info);

        byte[] output = FrameTestKit.Convert(source);

        FrameTestKit.Pixel(output, 2, 0, 0).Should().Be(((byte)0, (byte)0, (byte)0, (byte)255));
    }

    [Fact]
    public void TryConvert_PartialStandardUnspecifiedRangeFull_UsesBt601Full()
    {
        var info = new VideoColorInfo(ColorStandard.Unspecified, ColorRange.Full, ColorTransfer.Unspecified);
        using var source = FrameTestKit.Frame(2, 2, PixelFormat.NV12, UniformNv12(128, 128, 240), colorInfo: info);

        byte[] output = FrameTestKit.Convert(source);

        FrameTestKit.Pixel(output, 2, 0, 0).Should().Be(((byte)255, (byte)48, (byte)128, (byte)255));
    }

    [Fact]
    public void TryConvert_PartialRangeUnspecifiedStandardBt709_UsesBt709Full()
    {
        var info = new VideoColorInfo(ColorStandard.Bt709, ColorRange.Unspecified, ColorTransfer.Unspecified);
        using var source = FrameTestKit.Frame(2, 2, PixelFormat.NV12, UniformNv12(128, 128, 240), colorInfo: info);

        byte[] output = FrameTestKit.Convert(source);

        FrameTestKit.Pixel(output, 2, 0, 0).Should().Be(((byte)255, (byte)76, (byte)128, (byte)255));
    }

    [Fact]
    public void TryConvert_PartialRangeUnspecifiedStandardBt2020_UsesBt2020Full()
    {
        var info = new VideoColorInfo(ColorStandard.Bt2020, ColorRange.Unspecified, ColorTransfer.Unspecified);
        using var source = FrameTestKit.Frame(2, 2, PixelFormat.NV12, UniformNv12(128, 128, 240), colorInfo: info);

        byte[] output = FrameTestKit.Convert(source);

        FrameTestKit.Pixel(output, 2, 0, 0).Should().Be(((byte)255, (byte)64, (byte)128, (byte)255));
    }

    [Fact]
    public void TryConvert_SourceColorInfo_TakesPrecedenceOverFallback()
    {
        var sourceInfo = new VideoColorInfo(ColorStandard.Bt709, ColorRange.Full, ColorTransfer.Unspecified);
        var fallback = new VideoColorInfo(ColorStandard.Bt601, ColorRange.Limited, ColorTransfer.Unspecified);
        using var source = FrameTestKit.Frame(2, 2, PixelFormat.NV12, UniformNv12(128, 128, 240), colorInfo: sourceInfo);

        byte[] output = FrameTestKit.Convert(source, fallbackColorInfo: fallback);

        FrameTestKit.Pixel(output, 2, 0, 0).Should().Be(((byte)255, (byte)76, (byte)128, (byte)255));
    }

    [Fact]
    public void TryConvert_NullSourceColorInfo_UsesFallback()
    {
        var fallback = new VideoColorInfo(ColorStandard.Bt2020, ColorRange.Limited, ColorTransfer.Unspecified);
        using var source = FrameTestKit.Frame(2, 2, PixelFormat.NV12, UniformNv12(128, 128, 240));

        byte[] output = FrameTestKit.Convert(source, fallbackColorInfo: fallback);

        FrameTestKit.Pixel(output, 2, 0, 0).Should().Be(((byte)255, (byte)58, (byte)130, (byte)255));
    }

    [Fact]
    public void TryConvert_BothColorInfoNull_UsesBt601Full()
    {
        using var source = FrameTestKit.Frame(2, 2, PixelFormat.NV12, UniformNv12(128, 128, 240));

        byte[] output = FrameTestKit.Convert(source);

        FrameTestKit.Pixel(output, 2, 0, 0).Should().Be(((byte)255, (byte)48, (byte)128, (byte)255));
    }

    [Fact]
    public void TryConvert_Yuv420P_LimitedRangeWhite_ClampsTo255()
    {
        var info = new VideoColorInfo(ColorStandard.Bt601, ColorRange.Limited, ColorTransfer.Unspecified);
        byte[] yuv = [235, 235, 235, 235, 128, 128];
        using var source = FrameTestKit.Frame(2, 2, PixelFormat.YUV420P, yuv, colorInfo: info);

        byte[] output = FrameTestKit.Convert(source);

        FrameTestKit.Pixel(output, 2, 0, 0).Should().Be(((byte)255, (byte)255, (byte)255, (byte)255));
        FrameTestKit.Pixel(output, 2, 1, 1).Should().Be(((byte)255, (byte)255, (byte)255, (byte)255));
    }

    private static SoftwareFrameResource UniformFrame(ColorStandard standard, ColorRange range, ColorTransfer transfer)
        => FrameTestKit.Frame(2, 2, PixelFormat.NV12, UniformNv12(128, 128, 240),
            colorInfo: new VideoColorInfo(standard, range, transfer));
}
