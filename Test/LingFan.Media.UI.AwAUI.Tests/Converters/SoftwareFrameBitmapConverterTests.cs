using AwAUI;
using AwAUI.Graphics;
using LingFan.Media.Abstractions;
using LingFan.Media.UI.AwAUI;
using MediaPixelFormat = LingFan.Media.Abstractions.PixelFormat;

namespace LingFan.Media.UI.AwAUI.Tests;

// 软件帧回退转换的契约：BGRA/RGBA 通道顺序、YUV420P 灰度矩阵、显式色域与默认回退、不支持格式与截断数据时拒绝且不改位图。
// 期望值来自格式定义与标准矩阵手算常量，不复述实现。
public class SoftwareFrameBitmapConverterTests
{
    private static VideoFrame Frame(
        int width, int height, MediaPixelFormat format, byte[] data, int stride = 0,
        VideoColorInfo? sourceColorInfo = null, VideoColorInfo? frameColorInfo = null)
    {
        var memory = new Memory<byte>(data);
        var resource = stride > 0
            ? new SoftwareFrameResource(width, height, format, memory, stride, new NoopOwner())
            : new SoftwareFrameResource(width, height, format, memory);
        resource.ColorInfo = sourceColorInfo;
        return new VideoFrame(width, height, format, resource, TimeSpan.Zero, TimeSpan.Zero, true, frameColorInfo);
    }

    private sealed class NoopOwner : IDisposable
    {
        public void Dispose() { }
    }

    private static Bitmap NewBitmap(int width, int height) => new(new PixelSize(width, height));

    private static (byte R, byte G, byte B, byte A) Pixel(Bitmap bitmap, int x, int y)
    {
        var p = bitmap.GetRow(y).Slice(x * 4, 4);
        return (p[0], p[1], p[2], p[3]);
    }

    [Fact]
    public void TryConvert_Bgra32_SwapsRedAndBlueChannels()
    {
        // 每像素 [B,G,R,A]：像素 0=(10,20,30,255)，像素 1=(40,50,60,128)。
        byte[] bgra = [10, 20, 30, 255, 40, 50, 60, 128];
        using var frame = Frame(2, 1, MediaPixelFormat.BGRA32, bgra);
        using var bitmap = NewBitmap(2, 1);

        bool ok = SoftwareFrameBitmapConverter.TryConvert(frame, (SoftwareFrameResource)frame.Resource!, bitmap);

        ok.Should().BeTrue();
        Pixel(bitmap, 0, 0).Should().Be((30, 20, 10, 255));
        Pixel(bitmap, 1, 0).Should().Be((60, 50, 40, 255));
    }

    [Fact]
    public void TryConvert_Rgba32_CopiesChannelsAndForcesOpaqueAlpha()
    {
        byte[] rgba = [10, 20, 30, 0, 40, 50, 60, 0];
        using var frame = Frame(2, 1, MediaPixelFormat.RGBA32, rgba);
        using var bitmap = NewBitmap(2, 1);

        bool ok = SoftwareFrameBitmapConverter.TryConvert(frame, (SoftwareFrameResource)frame.Resource!, bitmap);

        ok.Should().BeTrue();
        Pixel(bitmap, 0, 0).Should().Be((10, 20, 30, 255));
        Pixel(bitmap, 1, 0).Should().Be((40, 50, 60, 255));
    }

    [Fact]
    public void TryConvert_Yuv420P_ExplicitBt601LimitedGray_WritesExpectedWhite()
    {
        // 2x2：Y 全 235，U/V 全 128；显式 BT.601 有限范围下 (235-16)*255/219 = 255。
        byte[] yuv = [235, 235, 235, 235, 128, 128];
        var limited = new VideoColorInfo(ColorStandard.Bt601, ColorRange.Limited, ColorTransfer.Unspecified);
        using var frame = Frame(2, 2, MediaPixelFormat.YUV420P, yuv, sourceColorInfo: limited);
        using var bitmap = NewBitmap(2, 2);

        bool ok = SoftwareFrameBitmapConverter.TryConvert(frame, (SoftwareFrameResource)frame.Resource!, bitmap);

        ok.Should().BeTrue();
        Pixel(bitmap, 0, 0).Should().Be((255, 255, 255, 255));
        Pixel(bitmap, 1, 1).Should().Be((255, 255, 255, 255));
    }

    [Fact]
    public void TryConvert_Yuv420P_UnspecifiedColor_UsesBt601Full()
    {
        // 未指定色域 → BT.601 Full：Y=235 输出 235（旧行为按有限范围会输出 255）。
        byte[] yuv = [235, 235, 235, 235, 128, 128];
        using var frame = Frame(2, 2, MediaPixelFormat.YUV420P, yuv);
        using var bitmap = NewBitmap(2, 2);

        bool ok = SoftwareFrameBitmapConverter.TryConvert(frame, (SoftwareFrameResource)frame.Resource!, bitmap);

        ok.Should().BeTrue();
        Pixel(bitmap, 0, 0).Should().Be((235, 235, 235, 255));
        Pixel(bitmap, 1, 1).Should().Be((235, 235, 235, 255));
    }

    [Fact]
    public void TryConvert_SourceColorInfoNull_UsesFrameColorInfoFallback()
    {
        // 源资源未带色域时取外层 VideoFrame.ColorInfo（BT.601 Limited）。
        byte[] yuv = [235, 235, 235, 235, 128, 128];
        var limited = new VideoColorInfo(ColorStandard.Bt601, ColorRange.Limited, ColorTransfer.Unspecified);
        using var frame = Frame(2, 2, MediaPixelFormat.YUV420P, yuv, frameColorInfo: limited);
        using var bitmap = NewBitmap(2, 2);

        bool ok = SoftwareFrameBitmapConverter.TryConvert(frame, (SoftwareFrameResource)frame.Resource!, bitmap);

        ok.Should().BeTrue();
        Pixel(bitmap, 0, 0).Should().Be((255, 255, 255, 255));
    }

    [Fact]
    public void TryConvert_UnsupportedFormat_ReturnsFalseAndLeavesBitmapUntouched()
    {
        using var frame = Frame(2, 2, MediaPixelFormat.P010, new byte[16]);
        using var bitmap = NewBitmap(2, 2);
        long versionBefore = bitmap.Version;

        bool ok = SoftwareFrameBitmapConverter.TryConvert(frame, (SoftwareFrameResource)frame.Resource!, bitmap);

        ok.Should().BeFalse();
        bitmap.Version.Should().Be(versionBefore);
        Pixel(bitmap, 0, 0).Should().Be((0, 0, 0, 0));
    }

    [Fact]
    public void TryConvert_TruncatedBgra_ReturnsFalseAndLeavesBitmapUntouched()
    {
        // 2x2 BGRA32 需要 16 字节，仅给 4 字节。
        using var frame = Frame(2, 2, MediaPixelFormat.BGRA32, [1, 2, 3, 255]);
        using var bitmap = NewBitmap(2, 2);
        long versionBefore = bitmap.Version;

        bool ok = SoftwareFrameBitmapConverter.TryConvert(frame, (SoftwareFrameResource)frame.Resource!, bitmap);

        ok.Should().BeFalse();
        bitmap.Version.Should().Be(versionBefore);
        Pixel(bitmap, 0, 0).Should().Be((0, 0, 0, 0));
    }

    [Fact]
    public void TryConvert_PaddedYuv420P_ReturnsFalse()
    {
        // 当前 YUV420P 路径只接受紧凑布局：stride=4 无法仅靠 Stride 判定平面布局，必须拒绝。
        using var frame = Frame(2, 2, MediaPixelFormat.YUV420P, new byte[16], stride: 4);
        using var bitmap = NewBitmap(2, 2);

        bool ok = SoftwareFrameBitmapConverter.TryConvert(frame, (SoftwareFrameResource)frame.Resource!, bitmap);

        ok.Should().BeFalse();
    }
}
