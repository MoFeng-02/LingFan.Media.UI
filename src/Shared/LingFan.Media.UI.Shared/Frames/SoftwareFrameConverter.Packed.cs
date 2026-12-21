namespace LingFan.Media.UI.Shared;

// SoftwareFrameConverter 的打包像素路径：BGRA32 / RGBA32 / RGB24 → BGRA32 或 RGBA32。
public static partial class SoftwareFrameConverter
{
    /// <summary>
    /// 转换一行打包像素（每像素 3 或 4 字节），按目标格式重排通道并把 alpha 置为 255。
    /// </summary>
    /// <param name="srcRow">源行首字节（已按源行跨度定位）。</param>
    /// <param name="kind">源打包格式。</param>
    /// <param name="width">像素宽度。</param>
    /// <param name="targetBgra">目标为 BGRA32 时 <see langword="true"/>，否则为 RGBA32。</param>
    /// <param name="dstRow">目标行首字节（已按目标行跨度定位）。</param>
    private static unsafe void ConvertPackedRow(byte* srcRow, SourceKind kind, int width, bool targetBgra, byte* dstRow)
    {
        // 打包布局：BGRA32 = [B,G,R,A]，RGBA32/RGB24 = [R,G,B,(A)]；G 恒在偏移 1。
        int srcROffset = kind == SourceKind.Bgra32 ? 2 : 0;
        int srcBOffset = kind == SourceKind.Bgra32 ? 0 : 2;
        int srcStep = kind == SourceKind.Rgb24 ? 3 : 4;
        int dstROffset = targetBgra ? 2 : 0;
        int dstBOffset = targetBgra ? 0 : 2;

        int s = 0;
        int d = 0;
        for (int x = 0; x < width; x++, s += srcStep, d += 4)
        {
            dstRow[d + dstBOffset] = srcRow[s + srcBOffset];
            dstRow[d + 1] = srcRow[s + 1];
            dstRow[d + dstROffset] = srcRow[s + srcROffset];
            dstRow[d + 3] = 255;
        }
    }
}
