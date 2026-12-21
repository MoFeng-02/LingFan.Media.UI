namespace LingFan.Media.UI.Shared;

/// <summary>
/// YUV→RGB 的标准矩阵与有效色域解析（BT.601 / BT.709 / BT.2020 × Full / Limited）。
/// </summary>
/// <remarks>
/// <para>色度系数取标准表的四位小数；有限范围的色度系数已包含 255/224 的展开，亮度按 (Y − 16) × 255/219 展开。</para>
/// <para>Q16 定点：亮度项与色度项合并后一次四舍五入（加半个单位再右移），结果饱和到 0..255。</para>
/// <para>未指定或未识别的标准按 BT.601，未指定或未识别的范围按 Full；<see cref="VideoColorInfo.Transfer"/> 不参与换算。</para>
/// </remarks>
internal readonly struct ColorMatrix
{
    private const int FixedShift = 16;
    private const int FixedOne = 1 << FixedShift;
    private const int FixedHalf = FixedOne >> 1;

    // 有限范围亮度展开系数 255/219 的 Q16 近似（四舍五入）。
    private const int LimitedYScale = (255 * FixedOne + 109) / 219;

    private readonly int _yScale;
    private readonly int _yOffset;
    private readonly int _kr;
    private readonly int _kgu;
    private readonly int _kgv;
    private readonly int _kb;

    private ColorMatrix(int yScale, int yOffset, int kr, int kgu, int kgv, int kb)
    {
        _yScale = yScale;
        _yOffset = yOffset;
        _kr = kr;
        _kgu = kgu;
        _kgv = kgv;
        _kb = kb;
    }

    /// <summary>
    /// 解析有效色域：<paramref name="info"/> 为空或未指定时回退 BT.601 Full；部分指定时缺项分别按 BT.601 与 Full 补齐。
    /// </summary>
    /// <param name="info">已合并的色域信息（源帧优先，其次外层回退）。</param>
    /// <returns>对应的转换矩阵。</returns>
    public static ColorMatrix Resolve(VideoColorInfo? info)
    {
        ColorStandard standard = ColorStandard.Bt601;
        bool limited = false;
        if (info is { } ci)
        {
            if (ci.Standard is ColorStandard.Bt601 or ColorStandard.Bt709 or ColorStandard.Bt2020)
                standard = ci.Standard;
            limited = ci.Range == ColorRange.Limited;
        }

        int yScale = limited ? LimitedYScale : FixedOne;
        int yOffset = limited ? 16 : 0;

        return standard switch
        {
            ColorStandard.Bt709 => limited
                ? new ColorMatrix(yScale, yOffset, Q16(17927), Q16(2132), Q16(5329), Q16(21125))
                : new ColorMatrix(yScale, yOffset, Q16(15748), Q16(1873), Q16(4681), Q16(18556)),
            ColorStandard.Bt2020 => limited
                ? new ColorMatrix(yScale, yOffset, Q16(16787), Q16(1874), Q16(6504), Q16(21418))
                : new ColorMatrix(yScale, yOffset, Q16(14746), Q16(1646), Q16(5714), Q16(18814)),
            _ => limited
                ? new ColorMatrix(yScale, yOffset, Q16(15960), Q16(3918), Q16(8130), Q16(20173))
                : new ColorMatrix(yScale, yOffset, Q16(14020), Q16(3441), Q16(7141), Q16(17720)),
        };
    }

    /// <summary>
    /// 把一个 YUV 像素换算为 RGB（各分量 0..255）。
    /// </summary>
    /// <param name="y">亮度分量（0..255）。</param>
    /// <param name="u">Cb 色度分量（0..255，以 128 为中心）。</param>
    /// <param name="v">Cr 色度分量（0..255，以 128 为中心）。</param>
    /// <param name="r">红色分量。</param>
    /// <param name="g">绿色分量。</param>
    /// <param name="b">蓝色分量。</param>
    public void ToRgb(int y, int u, int v, out byte r, out byte g, out byte b)
    {
        long luma = (long)(y - _yOffset) * _yScale;
        long du = u - 128;
        long dv = v - 128;

        r = Clamp((luma + _kr * dv + FixedHalf) >> FixedShift);
        g = Clamp((luma - _kgu * du - _kgv * dv + FixedHalf) >> FixedShift);
        b = Clamp((luma + _kb * du + FixedHalf) >> FixedShift);
    }

    // 四位小数系数转 Q16：value 以 1/10000 为单位。
    private static int Q16(int value) => (int)(((long)value * FixedOne + 5000) / 10000);

    private static byte Clamp(long value) => value <= 0 ? (byte)0 : value >= 255 ? (byte)255 : (byte)value;
}
