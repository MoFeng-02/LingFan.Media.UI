using LingFan.Media.Abstractions;
using LingFan.Media.UI.Shared;

namespace LingFan.Media.UI.Shared.Tests;

// 测试辅助：构造软件帧、假按行目标缓冲、从结果缓冲读取像素。
// 不共享任何可变状态：每个用例自行创建帧与缓冲。
internal static class FrameTestKit
{
    internal sealed class NoopOwner : IDisposable
    {
        public void Dispose() { }
    }

    /// <summary>按指定数据构造软件帧；stride 大于 0 时经零拷贝构造写入实际行跨度。</summary>
    public static SoftwareFrameResource Frame(
        int width, int height, PixelFormat format, byte[] data, int stride = 0, VideoColorInfo? colorInfo = null)
    {
        var memory = new Memory<byte>(data);
        var resource = stride > 0
            ? new SoftwareFrameResource(width, height, format, memory, stride, new NoopOwner())
            : new SoftwareFrameResource(width, height, format, memory);
        resource.ColorInfo = colorInfo;
        return resource;
    }

    /// <summary>转换到紧凑连续缓冲并断言成功，返回目标字节。</summary>
    public static byte[] Convert(
        SoftwareFrameResource source,
        PixelFormat targetFormat = PixelFormat.BGRA32,
        VideoColorInfo? fallbackColorInfo = null)
    {
        int stride = source.Width * 4;
        byte[] destination = new byte[stride * source.Height];
        SoftwareFrameConverter.TryConvert(source, destination, stride, targetFormat, fallbackColorInfo)
            .Should().BeTrue("测试向量本身应能被转换");
        return destination;
    }

    /// <summary>读取连续缓冲中 (x, y) 的像素，返回 (R, G, B, A)；stride 为 0 时按紧凑行宽计算。</summary>
    public static (byte R, byte G, byte B, byte A) Pixel(byte[] buffer, int width, int x, int y, PixelFormat format = PixelFormat.BGRA32, int stride = 0)
    {
        int rowBytes = stride > 0 ? stride : width * 4;
        int offset = y * rowBytes + x * 4;
        return format == PixelFormat.BGRA32
            ? (buffer[offset + 2], buffer[offset + 1], buffer[offset], buffer[offset + 3])
            : (buffer[offset], buffer[offset + 1], buffer[offset + 2], buffer[offset + 3]);
    }

    /// <summary>按行写入的假目标缓冲：每行独立数组，可让某行短于契约要求以验证先探测后写入。</summary>
    internal sealed class FakePixelBuffer : IFramePixelBuffer
    {
        private readonly byte[][] _rows;

        public FakePixelBuffer(int width, int height, PixelFormat format = PixelFormat.BGRA32, int stride = 0, int? shortRowIndex = null, int shortRowBytes = 0)
        {
            Width = width;
            Height = height;
            Format = format;
            Stride = stride > 0 ? stride : width * 4;
            _rows = new byte[height][];
            for (int y = 0; y < height; y++)
            {
                int length = y == shortRowIndex ? shortRowBytes : Stride;
                _rows[y] = new byte[length];
                Array.Fill(_rows[y], (byte)0xA5);
            }
        }

        public int Width { get; }

        public int Height { get; }

        public int Stride { get; }

        public PixelFormat Format { get; }

        public int GetRowCallCount { get; private set; }

        public Span<byte> GetRow(int y)
        {
            GetRowCallCount++;
            return _rows[y];
        }

        public byte[] Row(int y) => _rows[y];

        public (byte R, byte G, byte B, byte A) Pixel(int x, int y)
            => FrameTestKit.Pixel(_rows[y], Width, x, 0, Format, Stride);

        public void FillAll(byte value)
        {
            foreach (byte[] row in _rows)
                Array.Fill(row, value);
        }

        public void ShouldAllBe(byte value)
        {
            foreach (byte[] row in _rows)
                row.Should().AllBeEquivalentTo(value);
        }
    }
}
