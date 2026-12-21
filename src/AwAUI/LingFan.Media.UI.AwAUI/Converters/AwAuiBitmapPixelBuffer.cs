using LingFan.Media.UI.Shared;
using AwBitmap = AwAUI.Graphics.Bitmap;

namespace LingFan.Media.UI.AwAUI;

/// <summary>
/// 把 AwAUI 的 RGBA8888 位图适配为 <see cref="IFramePixelBuffer"/>，供 <see cref="SoftwareFrameConverter"/> 按行写入。
/// </summary>
/// <remarks>
/// 只做行缓冲映射：宽度、高度、行跨度（<see cref="Bitmap.RowBytes"/>）与格式（Rgba8888 → RGBA32）均取自位图本身。
/// 本适配器不修改位图内容版本，转换成功后的失效通知由调用方负责。
/// </remarks>
internal sealed class AwAuiBitmapPixelBuffer : IFramePixelBuffer
{
    private readonly AwBitmap _bitmap;

    /// <summary>包装一个预分配的 RGBA8888 位图。</summary>
    /// <param name="bitmap">目标位图（调用方须保证其格式为 Rgba8888）。</param>
    public AwAuiBitmapPixelBuffer(AwBitmap bitmap)
    {
        ArgumentNullException.ThrowIfNull(bitmap);
        _bitmap = bitmap;
    }

    /// <inheritdoc/>
    public int Width => _bitmap.Width;

    /// <inheritdoc/>
    public int Height => _bitmap.Height;

    /// <inheritdoc/>
    public int Stride => _bitmap.RowBytes;

    /// <inheritdoc/>
    public MediaPixelFormat Format => MediaPixelFormat.RGBA32;

    /// <inheritdoc/>
    public Span<byte> GetRow(int y) => _bitmap.GetRow(y);
}
