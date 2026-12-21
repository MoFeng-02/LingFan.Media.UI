namespace LingFan.Media.UI.Shared;

/// <summary>
/// 按行写入的目标像素缓冲（BGRA32 或 RGBA32，alpha 不透明）。
/// </summary>
/// <remarks>
/// 由宿主适配自己的位图或像素缓冲；转换器只在转换成功时写入，失败路径不修改任何行。
/// </remarks>
public interface IFramePixelBuffer
{
    /// <summary>目标宽度（像素），必须与源帧一致。</summary>
    int Width { get; }

    /// <summary>目标高度（像素），必须与源帧一致。</summary>
    int Height { get; }

    /// <summary>行字节数，必须不小于 <c>Width * 4</c>。</summary>
    int Stride { get; }

    /// <summary>目标像素格式，仅接受 <see cref="PixelFormat.BGRA32"/> 或 <see cref="PixelFormat.RGBA32"/>。</summary>
    PixelFormat Format { get; }

    /// <summary>取得第 <paramref name="y"/> 行的可写字节区间，长度必须不小于 <c>Width * 4</c>。</summary>
    /// <param name="y">行号，从 0 开始。</param>
    /// <returns>该行的可写像素字节。</returns>
    Span<byte> GetRow(int y);
}
