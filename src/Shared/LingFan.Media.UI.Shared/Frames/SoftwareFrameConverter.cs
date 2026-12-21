namespace LingFan.Media.UI.Shared;

/// <summary>
/// 把 <see cref="SoftwareFrameResource"/>（CPU 内存帧）转换为 32 位打包像素（BGRA32 或 RGBA32）。
/// </summary>
/// <remarks>
/// <para><b>支持的源格式</b>：BGRA32、RGBA32、RGB24、NV12、NV21、YUV420P、YUV422P、YUV444P；
/// 目标格式仅 BGRA32、RGBA32。10-bit（P010、YUV420P10）及其它格式返回 <see langword="false"/>。</para>
/// <para><b>色域</b>：有效色域取 <c>source.ColorInfo ?? fallbackColorInfo</c>；两者均为空或未指定时按 BT.601 Full；
/// 部分指定时未指定的标准按 BT.601、未指定的范围按 Full；<see cref="VideoColorInfo.Transfer"/> 不参与换算。
/// 子采样色度按双线性上采样（4:2:0 水平与垂直，4:2:2 仅水平，4:4:4 不插值），边界取最后一个色度样本。</para>
/// <para><b>布局</b>：打包源与 NV12/NV21 支持行跨度填充（<see cref="SoftwareFrameResource.Stride"/> 大于紧凑行宽）；
/// 平面 YUV420P/422P/444P 只接受紧凑布局（<c>Stride</c> 为 0 或等于宽度），带行填充时返回 <see langword="false"/>。</para>
/// <para><b>失败原子性</b>：所有校验（含目标逐行长度探测）在第一次写入前完成；返回 <see langword="false"/> 时不修改目标缓冲任何字节。
/// 成功时目标 alpha 恒为 255。</para>
/// <para><b>边界</b>：不分配内存、不接管帧所有权、不做缩放/旋转/裁剪/叠加。无共享可变状态；
/// 同一目标缓冲不得被并发写入，由调用方保证。</para>
/// </remarks>
public static partial class SoftwareFrameConverter
{
    /// <summary>
    /// 把软件帧转换到按行写入的目标像素缓冲（如宿主位图适配器）。
    /// </summary>
    /// <param name="source">源软件帧（尺寸取自资源本身）。</param>
    /// <param name="destination">目标像素缓冲（宽高须与源帧一致，格式须为 BGRA32 或 RGBA32，每行长度须不小于 <c>Width * 4</c>）。</param>
    /// <param name="fallbackColorInfo">当源帧的 <see cref="SoftwareFrameResource.ColorInfo"/> 为空时使用的色域信息；可为空。</param>
    /// <returns>转换成功返回 <see langword="true"/>；格式不支持、布局或长度不合法、尺寸不匹配返回 <see langword="false"/>，且不修改目标缓冲。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> 或 <paramref name="destination"/> 为 <see langword="null"/>。</exception>
    public static unsafe bool TryConvert(
        SoftwareFrameResource source,
        IFramePixelBuffer destination,
        VideoColorInfo? fallbackColorInfo = null)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(destination);

        if (!IsSupportedDestinationFormat(destination.Format))
            return false;

        int width = source.Width;
        int height = source.Height;
        if (width <= 0 || height <= 0)
            return false;
        if (destination.Width != width || destination.Height != height)
            return false;

        long rowBytes = (long)width * 4;
        if (rowBytes > int.MaxValue || destination.Stride < rowBytes)
            return false;

        // 先探测全部行长度，确保后续写入不会在中途才发现某行过短。
        for (int y = 0; y < height; y++)
        {
            if (destination.GetRow(y).Length < rowBytes)
                return false;
        }

        if (!TryGetSourceLayout(source, out SourceLayout layout))
            return false;

        ColorMatrix matrix = ColorMatrix.Resolve(source.ColorInfo ?? fallbackColorInfo);
        bool targetBgra = destination.Format == PixelFormat.BGRA32;

        fixed (byte* srcBase = source.Data.Span)
        {
            for (int y = 0; y < height; y++)
            {
                fixed (byte* dstRow = destination.GetRow(y))
                {
                    ConvertRow(srcBase, in layout, in matrix, targetBgra, y, dstRow);
                }
            }
        }

        return true;
    }

    /// <summary>
    /// 把软件帧转换到连续的目标缓冲（池化数组、staging 缓冲等）。
    /// </summary>
    /// <param name="source">源软件帧（目标宽高取 <see cref="SoftwareFrameResource.Width"/> 与 <see cref="SoftwareFrameResource.Height"/>）。</param>
    /// <param name="destination">目标缓冲；行间填充字节保持原样。</param>
    /// <param name="destinationStride">目标行字节数，须不小于 <c>source.Width * 4</c>；<c>destination.Length</c> 须不小于该跨度乘以高度。</param>
    /// <param name="destinationFormat">目标像素格式，仅接受 <see cref="PixelFormat.BGRA32"/> 或 <see cref="PixelFormat.RGBA32"/>。</param>
    /// <param name="fallbackColorInfo">当源帧的 <see cref="SoftwareFrameResource.ColorInfo"/> 为空时使用的色域信息；可为空。</param>
    /// <returns>转换成功返回 <see langword="true"/>；格式不支持、布局或长度不合法返回 <see langword="false"/>，且不修改目标缓冲。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> 为 <see langword="null"/>。</exception>
    public static unsafe bool TryConvert(
        SoftwareFrameResource source,
        Span<byte> destination,
        int destinationStride,
        PixelFormat destinationFormat,
        VideoColorInfo? fallbackColorInfo = null)
    {
        ArgumentNullException.ThrowIfNull(source);

        if (!IsSupportedDestinationFormat(destinationFormat))
            return false;

        int width = source.Width;
        int height = source.Height;
        if (width <= 0 || height <= 0)
            return false;

        long rowBytes = (long)width * 4;
        if (rowBytes > int.MaxValue || destinationStride < rowBytes)
            return false;
        if ((long)destinationStride * height > destination.Length)
            return false;

        if (!TryGetSourceLayout(source, out SourceLayout layout))
            return false;

        ColorMatrix matrix = ColorMatrix.Resolve(source.ColorInfo ?? fallbackColorInfo);
        bool targetBgra = destinationFormat == PixelFormat.BGRA32;

        fixed (byte* dstBase = destination)
        fixed (byte* srcBase = source.Data.Span)
        {
            for (int y = 0; y < height; y++)
            {
                ConvertRow(srcBase, in layout, in matrix, targetBgra, y, dstBase + (long)y * destinationStride);
            }
        }

        return true;
    }

    private static bool IsSupportedDestinationFormat(PixelFormat format)
        => format is PixelFormat.BGRA32 or PixelFormat.RGBA32;

    /// <summary>源帧的布局类别；决定走打包拷贝、半平面 NV 还是平面 YUV 路径。</summary>
    private enum SourceKind
    {
        Bgra32,
        Rgba32,
        Rgb24,
        Nv12,
        Nv21,
        Yuv420P,
        Yuv422P,
        Yuv444P,
    }

    /// <summary>校验通过后的源布局描述（所有偏移与长度均已确认落在 <see cref="SoftwareFrameResource.Data"/> 内）。</summary>
    private readonly struct SourceLayout
    {
        /// <summary>布局类别。</summary>
        public SourceKind Kind { get; init; }

        /// <summary>源帧宽度（像素）。</summary>
        public int Width { get; init; }

        /// <summary>打包格式与 NV 格式的行跨度（字节）；平面格式为紧凑宽度。</summary>
        public int Stride { get; init; }

        /// <summary>色度平面宽度（样本数）。</summary>
        public int ChromaWidth { get; init; }

        /// <summary>色度平面高度（行数）。</summary>
        public int ChromaHeight { get; init; }

        /// <summary>半平面 UV 起始偏移，或平面格式的 U 平面起始偏移（字节）。</summary>
        public int UOffset { get; init; }

        /// <summary>平面格式的 V 平面起始偏移（字节）；半平面格式不使用。</summary>
        public int VOffset { get; init; }
    }

    /// <summary>先校验源格式与布局，任何不满足都返回 <see langword="false"/>；不读取像素。</summary>
    private static bool TryGetSourceLayout(SoftwareFrameResource source, out SourceLayout layout)
    {
        layout = default;
        int width = source.Width;
        int height = source.Height;
        int dataLength = source.Data.Length;

        switch (source.Format)
        {
            case PixelFormat.BGRA32:
            case PixelFormat.RGBA32:
            case PixelFormat.RGB24:
            {
                int bytesPerPixel = source.Format == PixelFormat.RGB24 ? 3 : 4;
                long compactRowBytes = (long)width * bytesPerPixel;
                if (compactRowBytes > int.MaxValue)
                    return false;

                int stride = source.Stride > 0 ? source.Stride : (int)compactRowBytes;
                if (stride < compactRowBytes)
                    return false;

                long required = (long)(height - 1) * stride + compactRowBytes;
                if (dataLength < required)
                    return false;

                layout = new SourceLayout
                {
                    Kind = source.Format switch
                    {
                        PixelFormat.BGRA32 => SourceKind.Bgra32,
                        PixelFormat.RGBA32 => SourceKind.Rgba32,
                        _ => SourceKind.Rgb24,
                    },
                    Width = width,
                    Stride = stride,
                };
                return true;
            }

            case PixelFormat.NV12:
            case PixelFormat.NV21:
            {
                int stride = source.Stride > 0 ? source.Stride : width;
                int chromaWidth = (width + 1) / 2;
                int chromaRowBytes = chromaWidth * 2;
                // UV 行须容纳 ceil(Width/2) 对色度样本（奇数宽度时比 Y 行多 1 字节）。
                if (stride < width || stride < chromaRowBytes)
                    return false;

                int chromaHeight = (height + 1) / 2;
                long required = (long)stride * height + (long)stride * chromaHeight;
                if (dataLength < required)
                    return false;

                layout = new SourceLayout
                {
                    Kind = source.Format == PixelFormat.NV12 ? SourceKind.Nv12 : SourceKind.Nv21,
                    Width = width,
                    Stride = stride,
                    ChromaWidth = chromaWidth,
                    ChromaHeight = chromaHeight,
                    UOffset = stride * height,
                };
                return true;
            }

            case PixelFormat.YUV420P:
            case PixelFormat.YUV422P:
            case PixelFormat.YUV444P:
            {
                // 平面格式只能从单一 Stride 推断 Y 平面跨度，无法还原各色度平面的独立填充。
                if (source.Stride != 0 && source.Stride != width)
                    return false;

                int chromaWidth = source.Format == PixelFormat.YUV444P ? width : (width + 1) / 2;
                int chromaHeight = source.Format == PixelFormat.YUV420P ? (height + 1) / 2 : height;
                long ySize = (long)width * height;
                long chromaSize = (long)chromaWidth * chromaHeight;
                long required = ySize + chromaSize * 2;
                if (dataLength < required)
                    return false;

                layout = new SourceLayout
                {
                    Kind = source.Format switch
                    {
                        PixelFormat.YUV420P => SourceKind.Yuv420P,
                        PixelFormat.YUV422P => SourceKind.Yuv422P,
                        _ => SourceKind.Yuv444P,
                    },
                    Width = width,
                    Stride = width,
                    ChromaWidth = chromaWidth,
                    ChromaHeight = chromaHeight,
                    UOffset = (int)ySize,
                    VOffset = (int)(ySize + chromaSize),
                };
                return true;
            }

            default:
                return false;
        }
    }
}
