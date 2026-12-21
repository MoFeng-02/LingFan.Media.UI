using LingFan.Media.Abstractions;

namespace LingFan.Media.UI.Shared.Tests;

// YUV 路径判据：色域统一按 BT.601 Full（未指定时），色度上采样按双线性（4:2:0 水平+垂直、4:2:2 仅水平、4:4:4 不插值），
// 边界钳制到最后一个色度样本。期望的色度样本序列按公式 (a+b+1)>>1 与 (a+b+c+d+2)>>2 手算，
// 再按 BT.601 Full 矩阵换算为像素；与实现相互独立。
public class YuvFormatTests
{
    private static void AssertRows(byte[] output, int width, PixelFormat format, (byte R, byte G, byte B)[][] expected)
    {
        for (int y = 0; y < expected.Length; y++)
        {
            for (int x = 0; x < width; x++)
            {
                (byte R, byte G, byte B) e = expected[y][x];
                FrameTestKit.Pixel(output, width, x, y, format).Should().Be((e.R, e.G, e.B, (byte)255));
            }
        }
    }

    [Fact]
    public void TryConvert_Nv12AndNv21_InterpretChromaOrderOppositely()
    {
        // Y 全 128；同一份 UV 字节 (90,240)：NV12 视为 U=90,V=240；NV21 视为 V=90,U=240。
        byte[] nv12 = [128, 128, 128, 128, 90, 240];
        using var nv12Frame = FrameTestKit.Frame(2, 2, PixelFormat.NV12, nv12);
        using var nv21Frame = FrameTestKit.Frame(2, 2, PixelFormat.NV21, nv12);

        byte[] nv12Output = FrameTestKit.Convert(nv12Frame);
        byte[] nv21Output = FrameTestKit.Convert(nv21Frame);

        FrameTestKit.Pixel(nv12Output, 2, 0, 0).Should().Be(((byte)255, (byte)61, (byte)61, (byte)255));
        FrameTestKit.Pixel(nv21Output, 2, 0, 0).Should().Be(((byte)75, (byte)117, (byte)255, (byte)255));
        // 两个格式对同一份字节的红色/蓝色色度贡献互换，而不是同一结果。
        nv12Output.Should().NotEqual(nv21Output);
    }

    [Fact]
    public void TryConvert_Nv12_4x4_BilinearUpsamplesChromaWithEdgeClamp()
    {
        // 4x4 NV12：Y 全 128；2x2 色度网格 U=[[100,141],[181,220]]，V 全 128。
        byte[] data = new byte[24];
        for (int i = 0; i < 16; i++)
            data[i] = 128;
        byte[] uv =
        [
            100, 128, 141, 128,
            181, 128, 220, 128,
        ];
        uv.CopyTo(data, 16);
        using var source = FrameTestKit.Frame(4, 4, PixelFormat.NV12, data);

        byte[] output = FrameTestKit.Convert(source);

        // 采样后的 U 网格：y0 [100,121,141,141]；y1 [141,161,181,181]；y2/y3 [181,201,220,220]。
        AssertRows(output, 4, PixelFormat.BGRA32,
        [
            [(128, 138, 78), (128, 130, 116), (128, 124, 151), (128, 124, 151)],
            [(128, 124, 151), (128, 117, 186), (128, 110, 222), (128, 110, 222)],
            [(128, 110, 222), (128, 103, 255), (128, 96, 255), (128, 96, 255)],
            [(128, 110, 222), (128, 103, 255), (128, 96, 255), (128, 96, 255)],
        ]);
    }

    [Theory]
    [InlineData(PixelFormat.BGRA32)]
    [InlineData(PixelFormat.RGBA32)]
    public void TryConvert_Nv12_4x4_Bilinear_UsesRequestedDestinationLayout(PixelFormat target)
    {
        byte[] data = new byte[24];
        for (int i = 0; i < 16; i++)
            data[i] = 128;
        byte[] uv = [100, 128, 141, 128, 181, 128, 220, 128];
        uv.CopyTo(data, 16);
        using var source = FrameTestKit.Frame(4, 4, PixelFormat.NV12, data);

        byte[] output = FrameTestKit.Convert(source, target);

        FrameTestKit.Pixel(output, 4, 1, 1, target).Should().Be(((byte)128, (byte)117, (byte)186, (byte)255));
        FrameTestKit.Pixel(output, 4, 2, 2, target).Should().Be(((byte)128, (byte)96, (byte)255, (byte)255));
        if (target == PixelFormat.BGRA32)
            output.AsSpan(0, 4).ToArray().Should().Equal((byte)78, (byte)138, (byte)128, (byte)255);
        else
            output.AsSpan(0, 4).ToArray().Should().Equal((byte)128, (byte)138, (byte)78, (byte)255);
    }

    [Fact]
    public void TryConvert_Yuv420P_4x4_MatchesNv12BilinearSampling()
    {
        // 同一 2x2 色度网格的平面布局：Y 16 字节 + U 4 字节 + V 4 字节。
        byte[] data = new byte[24];
        for (int i = 0; i < 16; i++)
            data[i] = 128;
        data[16] = 100;
        data[17] = 141;
        data[18] = 181;
        data[19] = 220;
        for (int i = 20; i < 24; i++)
            data[i] = 128;
        using var source = FrameTestKit.Frame(4, 4, PixelFormat.YUV420P, data);

        byte[] output = FrameTestKit.Convert(source);

        AssertRows(output, 4, PixelFormat.BGRA32,
        [
            [(128, 138, 78), (128, 130, 116), (128, 124, 151), (128, 124, 151)],
            [(128, 124, 151), (128, 117, 186), (128, 110, 222), (128, 110, 222)],
            [(128, 110, 222), (128, 103, 255), (128, 96, 255), (128, 96, 255)],
            [(128, 110, 222), (128, 103, 255), (128, 96, 255), (128, 96, 255)],
        ]);
    }

    [Fact]
    public void TryConvert_Yuv422P_4x2_AveragesHorizontallyOnly()
    {
        // 4x2 YUV422P：Y 8 字节 128；U 两行 [100,141] / [181,220]；V 全 128。
        byte[] data = new byte[16];
        for (int i = 0; i < 8; i++)
            data[i] = 128;
        data[8] = 100;
        data[9] = 141;
        data[10] = 181;
        data[11] = 220;
        for (int i = 12; i < 16; i++)
            data[i] = 128;
        using var source = FrameTestKit.Frame(4, 2, PixelFormat.YUV422P, data);

        byte[] output = FrameTestKit.Convert(source);

        // 第 1 行直接使用第二行色度样本，不做垂直平均。
        AssertRows(output, 4, PixelFormat.BGRA32,
        [
            [(128, 138, 78), (128, 130, 116), (128, 124, 151), (128, 124, 151)],
            [(128, 110, 222), (128, 103, 255), (128, 96, 255), (128, 96, 255)],
        ]);
    }

    [Fact]
    public void TryConvert_Yuv444P_3x2_DoesNotUpsampleChroma()
    {
        // 3x2 YUV444P：Y 6 字节 128；U 每像素独立 [100,128,200] / [140,180,220]；V 全 128。
        byte[] data = new byte[18];
        for (int i = 0; i < 6; i++)
            data[i] = 128;
        byte[] u = [100, 128, 200, 140, 180, 220];
        u.CopyTo(data, 6);
        for (int i = 12; i < 18; i++)
            data[i] = 128;
        using var source = FrameTestKit.Frame(3, 2, PixelFormat.YUV444P, data);

        byte[] output = FrameTestKit.Convert(source);

        AssertRows(output, 3, PixelFormat.BGRA32,
        [
            [(128, 138, 78), (128, 128, 128), (128, 103, 255)],
            [(128, 124, 149), (128, 110, 220), (128, 96, 255)],
        ]);
    }

    [Fact]
    public void TryConvert_Nv12_OddWidthWithPaddedStride_ReadsCeilWidthChromaPairs()
    {
        // 3x3 NV12，stride=4：Y 行 3 字节有效 + 1 字节填充；UV 行 2 对（4 字节）：[100,128,200,128] / [140,128,220,128]。
        byte[] data = new byte[20];
        for (int y = 0; y < 3; y++)
        {
            data[y * 4] = 128;
            data[y * 4 + 1] = 128;
            data[y * 4 + 2] = 128;
            data[y * 4 + 3] = 0xFF;
        }
        byte[] uv =
        [
            100, 128, 200, 128,
            140, 128, 220, 128,
        ];
        uv.CopyTo(data, 12);
        using var source = FrameTestKit.Frame(3, 3, PixelFormat.NV12, data, stride: 4);

        byte[] output = FrameTestKit.Convert(source);

        AssertRows(output, 3, PixelFormat.BGRA32,
        [
            [(128, 138, 78), (128, 120, 167), (128, 103, 255)],
            [(128, 131, 114), (128, 115, 194), (128, 100, 255)],
            [(128, 124, 149), (128, 110, 220), (128, 96, 255)],
        ]);
    }

    [Fact]
    public void TryConvert_Yuv420P_OddDimensions_UsesCeilChromaLayout()
    {
        // 3x3 YUV420P：色度 2x2；Y 9 字节 128；U [100,200,140,220]；V 4 字节 128。
        byte[] data = new byte[17];
        for (int i = 0; i < 9; i++)
            data[i] = 128;
        data[9] = 100;
        data[10] = 200;
        data[11] = 140;
        data[12] = 220;
        for (int i = 13; i < 17; i++)
            data[i] = 128;
        using var source = FrameTestKit.Frame(3, 3, PixelFormat.YUV420P, data);

        byte[] output = FrameTestKit.Convert(source);

        AssertRows(output, 3, PixelFormat.BGRA32,
        [
            [(128, 138, 78), (128, 120, 167), (128, 103, 255)],
            [(128, 131, 114), (128, 115, 194), (128, 100, 255)],
            [(128, 124, 149), (128, 110, 220), (128, 96, 255)],
        ]);
    }

    [Fact]
    public void TryConvert_Yuv420P_ExplicitStrideEqualWidth_IsAcceptedAsCompact()
    {
        // 4x2 YUV420P，显式 Stride=Width=4：Y 8 字节 128；U [100,141]；V [128,128]。
        byte[] data = new byte[12];
        for (int i = 0; i < 8; i++)
            data[i] = 128;
        data[8] = 100;
        data[9] = 141;
        data[10] = 128;
        data[11] = 128;
        using var source = FrameTestKit.Frame(4, 2, PixelFormat.YUV420P, data, stride: 4);

        byte[] output = FrameTestKit.Convert(source);

        // 4:2:0 色度只有 1 行：垂直方向钳制到同一行，第 1 行与第 0 行结果一致。
        FrameTestKit.Pixel(output, 4, 0, 0).Should().Be(((byte)128, (byte)138, (byte)78, (byte)255));
        FrameTestKit.Pixel(output, 4, 1, 0).Should().Be(((byte)128, (byte)130, (byte)116, (byte)255));
        FrameTestKit.Pixel(output, 4, 2, 0).Should().Be(((byte)128, (byte)124, (byte)151, (byte)255));
        FrameTestKit.Pixel(output, 4, 3, 1).Should().Be(((byte)128, (byte)124, (byte)151, (byte)255));
    }
}
