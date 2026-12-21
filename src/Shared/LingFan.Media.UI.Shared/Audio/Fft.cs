using System.Runtime.CompilerServices;

namespace LingFan.Media.UI.Shared;

/// <summary>
/// Cooley-Tukey 基-2 原地 FFT（AOT 友好，无反射、无堆分配）。
/// 供宿主的音频可视化与频谱分析使用。
/// </summary>
/// <remarks>
/// <para>纯 CPU 同步计算，无 I/O、无异步。</para>
/// <para>仅用 <see cref="Span{T}"/> 原地交换与蝶形运算，不分配托管堆内存。</para>
/// <para>调用方须保证长度是大于 0 的 2 的幂；不满足时抛出 <see cref="ArgumentException"/>，输入保持不变。</para>
/// </remarks>
public static class Fft
{
    /// <summary>
    /// 原地正向 FFT（实数/虚数分量分开存放）。<paramref name="real"/> 与 <paramref name="imag"/> 原地被覆写为频域结果。
    /// </summary>
    /// <param name="real">实数分量（输入时域样本，输出频域实部）。长度须为大于 0 的 2 的幂。</param>
    /// <param name="imag">虚数分量（输入全零，输出频域虚部）。长度须等于 <paramref name="real"/>.Length。</param>
    /// <exception cref="ArgumentException">
    /// <paramref name="imag"/> 的长度与 <paramref name="real"/> 不同，或长度为 0、不是 2 的幂。
    /// </exception>
    public static void Forward(Span<float> real, Span<float> imag)
    {
        int n = real.Length;
        if (imag.Length != n)
            throw new ArgumentException("虚部长度必须与实部长度相等。", nameof(imag));
        if (n == 0 || (n & (n - 1)) != 0)
            throw new ArgumentException("FFT 长度必须为大于 0 的 2 的幂。", nameof(real));
        if (n == 1)
            return;

        // 1. 位反转排列
        for (int i = 1, j = 0; i < n; i++)
        {
            int bit = n >> 1;
            while ((j & bit) != 0)
            {
                j ^= bit;
                bit >>= 1;
            }
            j ^= bit;
            if (i < j)
            {
                (real[i], real[j]) = (real[j], real[i]);
                (imag[i], imag[j]) = (imag[j], imag[i]);
            }
        }

        // 2. 蝶形运算（自底向上，len = 2,4,8,...）
        for (int len = 2; len <= n; len <<= 1)
        {
            // 单位旋转因子（负频率，正向 FFT）
            double ang = -2.0 * Math.PI / len;
            float wr = (float)Math.Cos(ang);
            float wi = (float)Math.Sin(ang);
            int half = len >> 1;

            for (int i = 0; i < n; i += len)
            {
                float cr = 1f, ci = 0f;
                for (int k = 0; k < half; k++)
                {
                    int a = i + k;
                    int b = i + k + half;

                    float tr = real[b] * cr - imag[b] * ci;
                    float ti = real[b] * ci + imag[b] * cr;

                    real[b] = real[a] - tr;
                    imag[b] = imag[a] - ti;
                    real[a] += tr;
                    imag[a] += ti;

                    float ncr = cr * wr - ci * wi;
                    ci = cr * wi + ci * wr;
                    cr = ncr;
                }
            }
        }
    }

    /// <summary>
    /// 返回大于等于 <paramref name="value"/> 的最小 2 的幂，下限 8（避免极小 FFT 噪声放大）。
    /// </summary>
    /// <param name="value">期望的最小长度；小于等于 8 的值（含 0 与负数）都返回 8。</param>
    /// <returns>不小于 <paramref name="value"/> 且不小于 8 的 2 的幂。</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> 大于 2 的 30 次幂（1073741824）。</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int NextPow2(int value)
    {
        if (value > (1 << 30))
            throw new ArgumentOutOfRangeException(nameof(value), "长度上限为 2 的 30 次幂。");
        int p = 8;
        while (p < value)
            p <<= 1;
        return p;
    }
}
