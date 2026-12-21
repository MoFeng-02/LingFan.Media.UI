namespace LingFan.Media.UI.Shared;

// SoftwareFrameConverter 的行分派与 YUV 路径：NV12 / NV21 / YUV420P / YUV422P / YUV444P。
// 色度上采样：4:2:0 在奇数 x 取水平相邻平均、奇数 y 取垂直相邻平均（两者同时成立取四点平均）；
// 4:2:2 仅水平；4:4:4 不插值。右/下边界钳制到最后一个色度样本。
public static partial class SoftwareFrameConverter
{
    /// <summary>转换一行像素，按源布局类别分派到打包拷贝、半平面 NV 或平面 YUV 路径。</summary>
    /// <param name="srcBase">源帧数据首字节。</param>
    /// <param name="layout">已校验的源布局。</param>
    /// <param name="matrix">已解析的色域矩阵。</param>
    /// <param name="targetBgra">目标为 BGRA32 时 <see langword="true"/>，否则为 RGBA32。</param>
    /// <param name="y">当前行号（从 0 开始）。</param>
    /// <param name="dstRow">目标行首字节（已按目标行跨度定位）。</param>
    private static unsafe void ConvertRow(byte* srcBase, in SourceLayout layout, in ColorMatrix matrix, bool targetBgra, int y, byte* dstRow)
    {
        switch (layout.Kind)
        {
            case SourceKind.Bgra32:
            case SourceKind.Rgba32:
            case SourceKind.Rgb24:
                ConvertPackedRow(srcBase + (long)y * layout.Stride, layout.Kind, layout.Width, targetBgra, dstRow);
                break;

            case SourceKind.Nv12:
            case SourceKind.Nv21:
                ConvertNvRow(srcBase, in layout, in matrix, targetBgra, y, dstRow, swapUv: layout.Kind == SourceKind.Nv21);
                break;

            default:
                ConvertPlanarRow(srcBase, in layout, in matrix, targetBgra, y, dstRow);
                break;
        }
    }

    /// <summary>转换一行 NV12 / NV21（Y 平面 + 交错 UV 半平面）。</summary>
    /// <param name="srcBase">源帧数据首字节。</param>
    /// <param name="layout">已校验的源布局（<see cref="SourceLayout.UOffset"/> 为 UV 平面起点）。</param>
    /// <param name="matrix">已解析的色域矩阵。</param>
    /// <param name="targetBgra">目标为 BGRA32 时 <see langword="true"/>，否则为 RGBA32。</param>
    /// <param name="y">当前行号（从 0 开始）。</param>
    /// <param name="dstRow">目标行首字节。</param>
    /// <param name="swapUv">NV21 为 <see langword="true"/>（V 在前、U 在后），NV12 为 <see langword="false"/>。</param>
    private static unsafe void ConvertNvRow(
        byte* srcBase,
        in SourceLayout layout,
        in ColorMatrix matrix,
        bool targetBgra,
        int y,
        byte* dstRow,
        bool swapUv)
    {
        int width = layout.Width;
        int stride = layout.Stride;
        int lastCol = layout.ChromaWidth - 1;
        int uIndex = swapUv ? 1 : 0;
        int vIndex = swapUv ? 0 : 1;

        byte* yRow = srcBase + (long)y * stride;
        int chromaRow0 = y >> 1;
        int chromaRow1 = chromaRow0 < layout.ChromaHeight - 1 ? chromaRow0 + 1 : chromaRow0;
        bool vertical = (y & 1) != 0 && chromaRow1 != chromaRow0;

        byte* uvRow0 = srcBase + layout.UOffset + (long)chromaRow0 * stride;
        byte* uvRow1 = vertical ? srcBase + layout.UOffset + (long)chromaRow1 * stride : uvRow0;

        int dstROffset = targetBgra ? 2 : 0;
        int dstBOffset = targetBgra ? 0 : 2;

        for (int x = 0; x < width; x++)
        {
            int col0 = x >> 1;
            int col1 = col0 < lastCol ? col0 + 1 : col0;
            bool horizontal = (x & 1) != 0 && col1 != col0;

            int u00 = uvRow0[col0 * 2 + uIndex];
            int v00 = uvRow0[col0 * 2 + vIndex];
            int u;
            int v;

            if (horizontal && vertical)
            {
                int u01 = uvRow0[col1 * 2 + uIndex];
                int v01 = uvRow0[col1 * 2 + vIndex];
                int u10 = uvRow1[col0 * 2 + uIndex];
                int v10 = uvRow1[col0 * 2 + vIndex];
                int u11 = uvRow1[col1 * 2 + uIndex];
                int v11 = uvRow1[col1 * 2 + vIndex];
                u = (u00 + u01 + u10 + u11 + 2) >> 2;
                v = (v00 + v01 + v10 + v11 + 2) >> 2;
            }
            else if (horizontal)
            {
                u = (u00 + uvRow0[col1 * 2 + uIndex] + 1) >> 1;
                v = (v00 + uvRow0[col1 * 2 + vIndex] + 1) >> 1;
            }
            else if (vertical)
            {
                u = (u00 + uvRow1[col0 * 2 + uIndex] + 1) >> 1;
                v = (v00 + uvRow1[col0 * 2 + vIndex] + 1) >> 1;
            }
            else
            {
                u = u00;
                v = v00;
            }

            matrix.ToRgb(yRow[x], u, v, out byte r, out byte g, out byte b);
            WritePixel(dstRow + x * 4, r, g, b, dstROffset, dstBOffset);
        }
    }

    /// <summary>转换一行平面 YUV（YUV420P / YUV422P / YUV444P，紧凑布局）。</summary>
    /// <param name="srcBase">源帧数据首字节。</param>
    /// <param name="layout">已校验的源布局（U/V 平面偏移与色度尺寸）。</param>
    /// <param name="matrix">已解析的色域矩阵。</param>
    /// <param name="targetBgra">目标为 BGRA32 时 <see langword="true"/>，否则为 RGBA32。</param>
    /// <param name="y">当前行号（从 0 开始）。</param>
    /// <param name="dstRow">目标行首字节。</param>
    private static unsafe void ConvertPlanarRow(
        byte* srcBase,
        in SourceLayout layout,
        in ColorMatrix matrix,
        bool targetBgra,
        int y,
        byte* dstRow)
    {
        int width = layout.Width;
        int chromaWidth = layout.ChromaWidth;
        bool horizontalSubsampled = layout.Kind != SourceKind.Yuv444P;
        bool verticalSubsampled = layout.Kind == SourceKind.Yuv420P;
        int lastCol = chromaWidth - 1;

        byte* yRow = srcBase + (long)y * width;
        int chromaRow0 = verticalSubsampled ? y >> 1 : y;
        int chromaRow1 = verticalSubsampled && chromaRow0 < layout.ChromaHeight - 1 ? chromaRow0 + 1 : chromaRow0;
        bool vertical = verticalSubsampled && (y & 1) != 0 && chromaRow1 != chromaRow0;

        byte* uRow0 = srcBase + layout.UOffset + (long)chromaRow0 * chromaWidth;
        byte* vRow0 = srcBase + layout.VOffset + (long)chromaRow0 * chromaWidth;
        byte* uRow1 = vertical ? srcBase + layout.UOffset + (long)chromaRow1 * chromaWidth : uRow0;
        byte* vRow1 = vertical ? srcBase + layout.VOffset + (long)chromaRow1 * chromaWidth : vRow0;

        int dstROffset = targetBgra ? 2 : 0;
        int dstBOffset = targetBgra ? 0 : 2;

        for (int x = 0; x < width; x++)
        {
            int col0 = horizontalSubsampled ? x >> 1 : x;
            int col1 = horizontalSubsampled && col0 < lastCol ? col0 + 1 : col0;
            bool horizontal = horizontalSubsampled && (x & 1) != 0 && col1 != col0;

            int u00 = uRow0[col0];
            int v00 = vRow0[col0];
            int u;
            int v;

            if (horizontal && vertical)
            {
                u = (u00 + uRow0[col1] + uRow1[col0] + uRow1[col1] + 2) >> 2;
                v = (v00 + vRow0[col1] + vRow1[col0] + vRow1[col1] + 2) >> 2;
            }
            else if (horizontal)
            {
                u = (u00 + uRow0[col1] + 1) >> 1;
                v = (v00 + vRow0[col1] + 1) >> 1;
            }
            else if (vertical)
            {
                u = (u00 + uRow1[col0] + 1) >> 1;
                v = (v00 + vRow1[col0] + 1) >> 1;
            }
            else
            {
                u = u00;
                v = v00;
            }

            matrix.ToRgb(yRow[x], u, v, out byte r, out byte g, out byte b);
            WritePixel(dstRow + x * 4, r, g, b, dstROffset, dstBOffset);
        }
    }

    /// <summary>按目标格式写出一个不透明像素。</summary>
    /// <param name="dst">目标像素首字节。</param>
    /// <param name="r">红色分量。</param>
    /// <param name="g">绿色分量。</param>
    /// <param name="b">蓝色分量。</param>
    /// <param name="dstROffset">红色在目标像素内的字节偏移（BGRA32 为 2，RGBA32 为 0）。</param>
    /// <param name="dstBOffset">蓝色在目标像素内的字节偏移（BGRA32 为 0，RGBA32 为 2）。</param>
    private static unsafe void WritePixel(byte* dst, byte r, byte g, byte b, int dstROffset, int dstBOffset)
    {
        dst[dstROffset] = r;
        dst[1] = g;
        dst[dstBOffset] = b;
        dst[3] = 255;
    }
}
