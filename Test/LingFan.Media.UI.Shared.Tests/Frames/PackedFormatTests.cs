using LingFan.Media.Abstractions;

namespace LingFan.Media.UI.Shared.Tests;

// 打包像素路径判据：BGRA32/RGBA32/RGB24 → BGRA32/RGBA32 的通道映射、alpha 强制 255、
// 源 stride 填充忽略与目标按行写入。期望值来自像素布局定义（BGRA=[B,G,R,A]，RGBA=[R,G,B,A]）。
public class PackedFormatTests
{
    // 2x2 BGRA32，stride=12：每行 8 字节像素 + 4 字节 0xEE 填充。
    private static byte[] PaddedBgra()
    {
        // 两行像素各 8 字节，分别放在偏移 0 与 12；偏移 8..11 与 20..23 是行填充 0xEE。
        byte[] pixels =
        [
            10, 20, 30, 0, 40, 50, 60, 128,
            70, 80, 90, 255, 100, 110, 120, 64,
        ];
        byte[] data = new byte[24];
        pixels.AsSpan(0, 8).CopyTo(data.AsSpan(0, 8));
        pixels.AsSpan(8, 8).CopyTo(data.AsSpan(12, 8));
        Array.Fill(data, (byte)0xEE, 8, 4);
        Array.Fill(data, (byte)0xEE, 20, 4);
        return data;
    }

    [Fact]
    public void TryConvert_Bgra32ToBgra32_CopiesChannelsAndForcesOpaqueAlpha()
    {
        using var source = FrameTestKit.Frame(2, 2, PixelFormat.BGRA32, PaddedBgra(), stride: 12);

        byte[] output = FrameTestKit.Convert(source, PixelFormat.BGRA32);

        // 源 BGRA32 每像素 [B,G,R,A]：像素 0=(10,20,30,0)，像素 1=(40,50,60,128)。
        FrameTestKit.Pixel(output, 2, 0, 0).Should().Be(((byte)30, (byte)20, (byte)10, (byte)255));
        FrameTestKit.Pixel(output, 2, 1, 0).Should().Be(((byte)60, (byte)50, (byte)40, (byte)255));
        FrameTestKit.Pixel(output, 2, 0, 1).Should().Be(((byte)90, (byte)80, (byte)70, (byte)255));
        FrameTestKit.Pixel(output, 2, 1, 1).Should().Be(((byte)120, (byte)110, (byte)100, (byte)255));
        output.Should().HaveCount(16);
    }

    [Fact]
    public void TryConvert_Bgra32ToRgba32_SwapsRedAndBlue()
    {
        using var source = FrameTestKit.Frame(2, 2, PixelFormat.BGRA32, PaddedBgra(), stride: 12);

        byte[] output = FrameTestKit.Convert(source, PixelFormat.RGBA32);

        // 目标 RGBA32 原始字节：[R,G,B,A]。
        output.AsSpan(0, 4).ToArray().Should().Equal((byte)30, (byte)20, (byte)10, (byte)255);
        output.AsSpan(4, 4).ToArray().Should().Equal((byte)60, (byte)50, (byte)40, (byte)255);
        output.AsSpan(8, 4).ToArray().Should().Equal((byte)90, (byte)80, (byte)70, (byte)255);
        output.AsSpan(12, 4).ToArray().Should().Equal((byte)120, (byte)110, (byte)100, (byte)255);
        FrameTestKit.Pixel(output, 2, 0, 0, PixelFormat.RGBA32).Should().Be(((byte)30, (byte)20, (byte)10, (byte)255));
    }

    [Fact]
    public void TryConvert_Rgba32ToBgra32_SwapsRedAndBlue()
    {
        byte[] rgba = [10, 20, 30, 0, 40, 50, 60, 128, 70, 80, 90, 255, 100, 110, 120, 64];
        using var source = FrameTestKit.Frame(2, 2, PixelFormat.RGBA32, rgba);

        byte[] output = FrameTestKit.Convert(source, PixelFormat.BGRA32);

        // 目标 BGRA32 原始字节：[B,G,R,A]。
        output.AsSpan(0, 4).ToArray().Should().Equal((byte)30, (byte)20, (byte)10, (byte)255);
        output.AsSpan(4, 4).ToArray().Should().Equal((byte)60, (byte)50, (byte)40, (byte)255);
        output.AsSpan(8, 4).ToArray().Should().Equal((byte)90, (byte)80, (byte)70, (byte)255);
        output.AsSpan(12, 4).ToArray().Should().Equal((byte)120, (byte)110, (byte)100, (byte)255);
        FrameTestKit.Pixel(output, 2, 0, 0).Should().Be(((byte)10, (byte)20, (byte)30, (byte)255));
        FrameTestKit.Pixel(output, 2, 1, 1).Should().Be(((byte)100, (byte)110, (byte)120, (byte)255));
    }

    [Fact]
    public void TryConvert_Rgba32ToRgba32_CopiesChannelsAndForcesOpaqueAlpha()
    {
        byte[] rgba = [10, 20, 30, 0, 40, 50, 60, 128, 70, 80, 90, 255, 100, 110, 120, 64];
        using var source = FrameTestKit.Frame(2, 2, PixelFormat.RGBA32, rgba);

        byte[] output = FrameTestKit.Convert(source, PixelFormat.RGBA32);

        output.AsSpan(0, 4).ToArray().Should().Equal((byte)10, (byte)20, (byte)30, (byte)255);
        output.AsSpan(4, 4).ToArray().Should().Equal((byte)40, (byte)50, (byte)60, (byte)255);
        output.AsSpan(8, 4).ToArray().Should().Equal((byte)70, (byte)80, (byte)90, (byte)255);
        output.AsSpan(12, 4).ToArray().Should().Equal((byte)100, (byte)110, (byte)120, (byte)255);
    }

    [Fact]
    public void TryConvert_Rgb24WithStridePadding_ToBgra32_MapsChannelsAndAlpha()
    {
        // 2x2 RGB24，stride=8：每行 6 字节像素 + 2 字节 0xEE 填充。
        byte[] rgb24 =
        [
            10, 20, 30, 40, 50, 60, 0xEE, 0xEE,
            70, 80, 90, 100, 110, 120, 0xEE, 0xEE,
        ];
        using var source = FrameTestKit.Frame(2, 2, PixelFormat.RGB24, rgb24, stride: 8);

        byte[] output = FrameTestKit.Convert(source, PixelFormat.BGRA32);

        // 源 RGB24 每像素 [R,G,B]：像素 0=(10,20,30)，像素 1=(40,50,60)。
        FrameTestKit.Pixel(output, 2, 0, 0).Should().Be(((byte)10, (byte)20, (byte)30, (byte)255));
        FrameTestKit.Pixel(output, 2, 1, 0).Should().Be(((byte)40, (byte)50, (byte)60, (byte)255));
        FrameTestKit.Pixel(output, 2, 0, 1).Should().Be(((byte)70, (byte)80, (byte)90, (byte)255));
        FrameTestKit.Pixel(output, 2, 1, 1).Should().Be(((byte)100, (byte)110, (byte)120, (byte)255));
    }

    [Fact]
    public void TryConvert_Rgb24ToRgba32_MapsChannelsAndAlpha()
    {
        byte[] rgb24 = [10, 20, 30, 40, 50, 60, 70, 80, 90, 100, 110, 120];
        using var source = FrameTestKit.Frame(2, 2, PixelFormat.RGB24, rgb24);

        byte[] output = FrameTestKit.Convert(source, PixelFormat.RGBA32);

        output.AsSpan(0, 4).ToArray().Should().Equal((byte)10, (byte)20, (byte)30, (byte)255);
        output.AsSpan(4, 4).ToArray().Should().Equal((byte)40, (byte)50, (byte)60, (byte)255);
        output.AsSpan(8, 4).ToArray().Should().Equal((byte)70, (byte)80, (byte)90, (byte)255);
        output.AsSpan(12, 4).ToArray().Should().Equal((byte)100, (byte)110, (byte)120, (byte)255);
    }

    [Fact]
    public void TryConvert_PackedWithStrideZero_FallsBackToCompactRowBytes()
    {
        byte[] bgra = [10, 20, 30, 255, 40, 50, 60, 255];
        using var source = FrameTestKit.Frame(2, 1, PixelFormat.BGRA32, bgra);

        byte[] output = FrameTestKit.Convert(source, PixelFormat.BGRA32);

        FrameTestKit.Pixel(output, 2, 0, 0).Should().Be(((byte)30, (byte)20, (byte)10, (byte)255));
        FrameTestKit.Pixel(output, 2, 1, 0).Should().Be(((byte)60, (byte)50, (byte)40, (byte)255));
    }

    [Fact]
    public void TryConvert_Interface_Bgra32ToRgba32_WritesRowsAndPreservesRowPadding()
    {
        using var source = FrameTestKit.Frame(2, 2, PixelFormat.BGRA32, PaddedBgra(), stride: 12);
        var destination = new FrameTestKit.FakePixelBuffer(2, 2, PixelFormat.RGBA32, stride: 12);

        bool ok = SoftwareFrameConverter.TryConvert(source, destination);

        ok.Should().BeTrue();
        destination.Pixel(0, 0).Should().Be(((byte)30, (byte)20, (byte)10, (byte)255));
        destination.Pixel(1, 0).Should().Be(((byte)60, (byte)50, (byte)40, (byte)255));
        destination.Pixel(0, 1).Should().Be(((byte)90, (byte)80, (byte)70, (byte)255));
        destination.Pixel(1, 1).Should().Be(((byte)120, (byte)110, (byte)100, (byte)255));
        // 每行 8..11 字节是填充，必须保持哨兵。
        destination.Row(0).AsSpan(8, 4).ToArray().Should().Equal((byte)0xA5, (byte)0xA5, (byte)0xA5, (byte)0xA5);
        destination.Row(1).AsSpan(8, 4).ToArray().Should().Equal((byte)0xA5, (byte)0xA5, (byte)0xA5, (byte)0xA5);
    }
}
