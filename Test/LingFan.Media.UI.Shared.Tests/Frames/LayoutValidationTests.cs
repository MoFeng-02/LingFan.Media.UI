using LingFan.Media.Abstractions;

namespace LingFan.Media.UI.Shared.Tests;

// 布局、校验与失败原子性判据（对抗/边界）：
// 任何 false 路径都不允许改动目标缓冲一个字节；因此所有拒绝用例都把目标预填 0xA5 并逐字节比对。
public class LayoutValidationTests
{
    private const byte Sentinel = 0xA5;

    private static byte[] UniformNv12(byte y = 128, byte u = 128, byte v = 128) => [y, y, y, y, u, v];

    private static void AssertRejectedContinuous(SoftwareFrameResource source, byte[] destination, int stride, PixelFormat target = PixelFormat.BGRA32)
    {
        byte[] before = (byte[])destination.Clone();
        SoftwareFrameConverter.TryConvert(source, destination, stride, target).Should().BeFalse();
        destination.Should().Equal(before);
    }

    private static void AssertRejectedBuffer(SoftwareFrameResource source, FrameTestKit.FakePixelBuffer destination, VideoColorInfo? fallback = null)
    {
        SoftwareFrameConverter.TryConvert(source, destination, fallback).Should().BeFalse();
        destination.ShouldAllBe(Sentinel);
    }

    [Fact]
    public void TryConvert_Interface_SecondRowTooShort_ReturnsFalseAndLeavesAllRowsUntouched()
    {
        // 第 0 行长度足够、第 1 行短 1 字节：若边写边探测，第 0 行会被写脏；必须先探测所有行再写。
        using var source = FrameTestKit.Frame(2, 2, PixelFormat.NV12, UniformNv12());
        var destination = new FrameTestKit.FakePixelBuffer(2, 2, PixelFormat.BGRA32, stride: 8, shortRowIndex: 1, shortRowBytes: 7);

        AssertRejectedBuffer(source, destination);
    }

    [Fact]
    public void TryConvert_Interface_DestinationWidthMismatch_ReturnsFalseAndUntouched()
    {
        using var source = FrameTestKit.Frame(2, 2, PixelFormat.NV12, UniformNv12());
        var destination = new FrameTestKit.FakePixelBuffer(3, 2);

        AssertRejectedBuffer(source, destination);
    }

    [Fact]
    public void TryConvert_Interface_DestinationHeightMismatch_ReturnsFalseAndUntouched()
    {
        using var source = FrameTestKit.Frame(2, 2, PixelFormat.NV12, UniformNv12());
        var destination = new FrameTestKit.FakePixelBuffer(2, 3);

        AssertRejectedBuffer(source, destination);
    }

    [Theory]
    [InlineData(PixelFormat.RGB24)]
    [InlineData(PixelFormat.NV12)]
    [InlineData(PixelFormat.P010)]
    public void TryConvert_Interface_UnsupportedDestinationFormat_ReturnsFalseAndUntouched(PixelFormat target)
    {
        using var source = FrameTestKit.Frame(2, 2, PixelFormat.NV12, UniformNv12());
        var destination = new FrameTestKit.FakePixelBuffer(2, 2, target);

        AssertRejectedBuffer(source, destination);
    }

    [Fact]
    public void TryConvert_Interface_DestinationStrideTooSmall_ReturnsFalseAndUntouched()
    {
        using var source = FrameTestKit.Frame(2, 2, PixelFormat.NV12, UniformNv12());
        var destination = new FrameTestKit.FakePixelBuffer(2, 2, PixelFormat.BGRA32, stride: 4);

        AssertRejectedBuffer(source, destination);
    }

    [Fact]
    public void TryConvert_Interface_NullSource_ThrowsArgumentNullException()
    {
        var destination = new FrameTestKit.FakePixelBuffer(2, 2);

        Action act = () => SoftwareFrameConverter.TryConvert(null!, destination);

        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void TryConvert_Interface_NullDestination_ThrowsArgumentNullException()
    {
        using var source = FrameTestKit.Frame(2, 2, PixelFormat.NV12, UniformNv12());

        Action act = () => SoftwareFrameConverter.TryConvert(source, (IFramePixelBuffer)null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("destination");
    }

    [Fact]
    public void TryConvert_Continuous_NullSource_ThrowsArgumentNullException()
    {
        byte[] destination = new byte[16];

        Action act = () => SoftwareFrameConverter.TryConvert(null!, destination, 8, PixelFormat.BGRA32);

        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void TryConvert_Continuous_DestinationTooShort_ReturnsFalseAndUntouched()
    {
        using var source = FrameTestKit.Frame(2, 2, PixelFormat.NV12, UniformNv12());
        byte[] destination = new byte[23];
        Array.Fill(destination, Sentinel);

        AssertRejectedContinuous(source, destination, stride: 12);
    }

    [Fact]
    public void TryConvert_Continuous_StrideSmallerThanRowBytes_ReturnsFalseAndUntouched()
    {
        using var source = FrameTestKit.Frame(2, 2, PixelFormat.NV12, UniformNv12());
        byte[] destination = new byte[32];
        Array.Fill(destination, Sentinel);

        AssertRejectedContinuous(source, destination, stride: 4);
        AssertRejectedContinuous(source, destination, stride: -1);
    }

    [Theory]
    [InlineData(PixelFormat.RGB24)]
    [InlineData(PixelFormat.NV12)]
    [InlineData(PixelFormat.P010)]
    public void TryConvert_Continuous_UnsupportedDestinationFormat_ReturnsFalseAndUntouched(PixelFormat target)
    {
        using var source = FrameTestKit.Frame(2, 2, PixelFormat.NV12, UniformNv12());
        byte[] destination = new byte[32];
        Array.Fill(destination, Sentinel);

        AssertRejectedContinuous(source, destination, stride: 12, target);
    }

    [Fact]
    public void TryConvert_Continuous_RowPaddingBytesRemainUntouched()
    {
        // 2x2 NV12 灰阶（Y=128, UV=128），目标 stride=12：每行 8 字节像素 + 4 字节填充。
        using var source = FrameTestKit.Frame(2, 2, PixelFormat.NV12, UniformNv12());
        byte[] destination = new byte[24];
        Array.Fill(destination, Sentinel);

        bool ok = SoftwareFrameConverter.TryConvert(source, destination, 12, PixelFormat.BGRA32);

        ok.Should().BeTrue();
        for (int y = 0; y < 2; y++)
        {
            FrameTestKit.Pixel(destination, 2, 0, y, stride: 12).Should().Be(((byte)128, (byte)128, (byte)128, (byte)255));
            FrameTestKit.Pixel(destination, 2, 1, y, stride: 12).Should().Be(((byte)128, (byte)128, (byte)128, (byte)255));
            destination.AsSpan(y * 12 + 8, 4).ToArray().Should().Equal(Sentinel, Sentinel, Sentinel, Sentinel);
        }
    }

    [Theory]
    [InlineData(0, 2)]
    [InlineData(2, 0)]
    [InlineData(-2, 2)]
    [InlineData(2, -1)]
    public void TryConvert_SourceWithNonPositiveDimensions_ReturnsFalseAndUntouched(int width, int height)
    {
        using var source = new SoftwareFrameResource(width, height, PixelFormat.NV12, new byte[16]);
        byte[] destination = new byte[32];
        Array.Fill(destination, Sentinel);

        AssertRejectedContinuous(source, destination, stride: 8);
    }

    [Theory]
    [InlineData(PixelFormat.BGRA32, 15)]
    [InlineData(PixelFormat.BGRA32, 4)]
    [InlineData(PixelFormat.RGBA32, 15)]
    [InlineData(PixelFormat.RGB24, 11)]
    public void TryConvert_Packed_TruncatedData_ReturnsFalseAndUntouched(PixelFormat format, int length)
    {
        using var source = FrameTestKit.Frame(2, 2, format, new byte[length]);
        byte[] destination = new byte[16];
        Array.Fill(destination, Sentinel);

        AssertRejectedContinuous(source, destination, stride: 8);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(4)]
    public void TryConvert_Nv12_TruncatedData_ReturnsFalseAndUntouched(int length)
    {
        // 2x2 紧凑 NV12 需要 4（Y）+ 2（UV）= 6 字节；4 字节时只有 Y 平面没有 UV。
        using var source = FrameTestKit.Frame(2, 2, PixelFormat.NV12, new byte[length]);
        byte[] destination = new byte[16];
        Array.Fill(destination, Sentinel);

        AssertRejectedContinuous(source, destination, stride: 8);
    }

    [Fact]
    public void TryConvert_Nv12_PaddedStrideTruncatedByOneByte_ReturnsFalseAndUntouched()
    {
        // 2x2，stride=4：需要 4*2 + 4*1 = 12 字节，仅给 11 字节。
        using var source = FrameTestKit.Frame(2, 2, PixelFormat.NV12, new byte[11], stride: 4);
        byte[] destination = new byte[16];
        Array.Fill(destination, Sentinel);

        AssertRejectedContinuous(source, destination, stride: 8);
    }

    [Theory]
    [InlineData(PixelFormat.YUV420P, 5)]
    [InlineData(PixelFormat.YUV422P, 7)]
    [InlineData(PixelFormat.YUV444P, 11)]
    public void TryConvert_Planar_TruncatedData_ReturnsFalseAndUntouched(PixelFormat format, int length)
    {
        // 2x2：420P 需 4+1+1=6；422P 需 4+2+2=8；444P 需 4+4+4=12。
        using var source = FrameTestKit.Frame(2, 2, format, new byte[length]);
        byte[] destination = new byte[16];
        Array.Fill(destination, Sentinel);

        AssertRejectedContinuous(source, destination, stride: 8);
    }

    [Theory]
    [InlineData(PixelFormat.YUV420P)]
    [InlineData(PixelFormat.YUV422P)]
    [InlineData(PixelFormat.YUV444P)]
    public void TryConvert_Planar_WithPaddedStride_ReturnsFalseAndUntouched(PixelFormat format)
    {
        // 4x2 平面 YUV，stride=8（非紧凑）：单一 Stride 无法推断各色度平面的填充，必须明确拒绝。
        using var source = FrameTestKit.Frame(4, 2, format, new byte[128], stride: 8);
        byte[] destination = new byte[32];
        Array.Fill(destination, Sentinel);

        AssertRejectedContinuous(source, destination, stride: 16);
    }

    [Theory]
    [InlineData(PixelFormat.P010)]
    [InlineData(PixelFormat.YUV420P10)]
    [InlineData((PixelFormat)999)]
    public void TryConvert_UnsupportedSourceFormat_ReturnsFalseAndUntouched(PixelFormat format)
    {
        using var source = FrameTestKit.Frame(2, 2, format, new byte[64]);
        byte[] destination = new byte[16];
        Array.Fill(destination, Sentinel);

        AssertRejectedContinuous(source, destination, stride: 8);
    }

    [Theory]
    [InlineData(PixelFormat.BGRA32, 2, 2, 4)]
    [InlineData(PixelFormat.RGB24, 2, 1, 4)]
    public void TryConvert_Packed_StrideSmallerThanRowBytes_ReturnsFalseAndUntouched(PixelFormat format, int width, int height, int stride)
    {
        using var source = FrameTestKit.Frame(width, height, format, new byte[64], stride: stride);
        byte[] destination = new byte[64];
        Array.Fill(destination, Sentinel);

        AssertRejectedContinuous(source, destination, stride: width * 4);
    }

    [Fact]
    public void TryConvert_Nv12_StrideSmallerThanWidth_ReturnsFalseAndUntouched()
    {
        using var source = FrameTestKit.Frame(2, 2, PixelFormat.NV12, new byte[16], stride: 1);
        byte[] destination = new byte[16];
        Array.Fill(destination, Sentinel);

        AssertRejectedContinuous(source, destination, stride: 8);
    }

    [Fact]
    public void TryConvert_Nv12_OddWidthWithoutRoomForLastChromaPair_ReturnsFalseAndUntouched()
    {
        // 3x3，stride=3：长度足够（3*3 + 3*2 = 15），但 UV 行只有 3 字节，放不下 ceil(3/2)=2 对色度样本（4 字节）。
        using var source = FrameTestKit.Frame(3, 3, PixelFormat.NV12, new byte[15], stride: 3);
        byte[] destination = new byte[36];
        Array.Fill(destination, Sentinel);

        AssertRejectedContinuous(source, destination, stride: 12);
    }

    [Fact]
    public void TryConvert_Packed_WithStridePadding_RequiresOnlyLastRowRowBytes()
    {
        // 2x2 BGRA32，stride=12：合法长度 = (2-1)*12 + 8 = 20（无需为最后一行的尾部填充准备字节）。
        byte[] data = new byte[20];
        data[0] = 10; data[1] = 20; data[2] = 30; data[3] = 255;
        data[4] = 40; data[5] = 50; data[6] = 60; data[7] = 255;
        data[12] = 70; data[13] = 80; data[14] = 90; data[15] = 255;
        data[16] = 100; data[17] = 110; data[18] = 120; data[19] = 255;

        using var okSource = FrameTestKit.Frame(2, 2, PixelFormat.BGRA32, data, stride: 12);
        byte[] output = FrameTestKit.Convert(okSource, PixelFormat.BGRA32);
        FrameTestKit.Pixel(output, 2, 0, 1).Should().Be(((byte)90, (byte)80, (byte)70, (byte)255));
        FrameTestKit.Pixel(output, 2, 1, 1).Should().Be(((byte)120, (byte)110, (byte)100, (byte)255));

        using var truncated = FrameTestKit.Frame(2, 2, PixelFormat.BGRA32, data.AsSpan(0, 19).ToArray(), stride: 12);
        byte[] destination = new byte[16];
        Array.Fill(destination, Sentinel);
        AssertRejectedContinuous(truncated, destination, stride: 8);
    }
}
