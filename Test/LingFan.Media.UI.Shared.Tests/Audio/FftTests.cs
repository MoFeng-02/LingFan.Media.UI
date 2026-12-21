namespace LingFan.Media.UI.Shared.Tests;

// 判据：FFT 输出与按定义独立计算的直接 DFT 在单精度误差界内一致；
// 冲激、常数、单频余弦/正弦的解析结果可手算；非法长度按契约抛异常且不改输入。
public class FftTests
{
    private static (float[] Real, float[] Imag) Forward(float[] input)
    {
        var real = (float[])input.Clone();
        var imag = new float[input.Length];
        Fft.Forward(real, imag);
        return (real, imag);
    }

    [Theory]
    [InlineData(8)]
    [InlineData(16)]
    [InlineData(64)]
    [InlineData(256)]
    public void Forward_MatchesDirectDft(int n)
    {
        var input = new double[n];
        for (int i = 0; i < n; i++)
            input[i] = Math.Sin(i * 0.37) + 0.5 * Math.Cos(i * 0.11) - 0.25 * Math.Sin(i * 1.9 + 0.3);

        var (real, imag) = Forward(Array.ConvertAll(input, v => (float)v));

        // X[k] = sum_i x[i] * exp(-j*2*pi*k*i/n)，用 double 直接计算，不经过基-2 分解。
        double maxError = 0;
        for (int k = 0; k < n; k++)
        {
            double sumRe = 0;
            double sumIm = 0;
            for (int i = 0; i < n; i++)
            {
                double angle = -2.0 * Math.PI * k * i / n;
                sumRe += input[i] * Math.Cos(angle);
                sumIm += input[i] * Math.Sin(angle);
            }
            maxError = Math.Max(maxError, Math.Abs(real[k] - sumRe));
            maxError = Math.Max(maxError, Math.Abs(imag[k] - sumIm));
        }

        // 单精度旋转因子递推的累计误差随长度增长；256 点、幅值和约 450 时误差界取 0.02。
        maxError.Should().BeLessThan(0.02);
    }

    [Fact]
    public void Forward_Impulse_HasUnitMagnitudeAtEveryBin()
    {
        const int n = 32;
        var real = new float[n];
        var imag = new float[n];
        real[0] = 1f;

        Fft.Forward(real, imag);

        for (int k = 0; k < n; k++)
        {
            real[k].Should().BeApproximately(1f, 1e-5f);
            imag[k].Should().BeApproximately(0f, 1e-5f);
        }
    }

    [Fact]
    public void Forward_Constant_HasAllEnergyAtBinZero()
    {
        const int n = 64;
        var real = new float[n];
        Array.Fill(real, 2f);
        var imag = new float[n];

        Fft.Forward(real, imag);

        real[0].Should().BeApproximately(2f * n, 1e-3f);
        imag[0].Should().BeApproximately(0f, 1e-3f);
        for (int k = 1; k < n; k++)
        {
            real[k].Should().BeApproximately(0f, 1e-3f);
            imag[k].Should().BeApproximately(0f, 1e-3f);
        }
    }

    [Fact]
    public void Forward_Cosine_IsSplitEquallyBetweenConjugateBins()
    {
        const int n = 64;
        const int k0 = 5;
        var real = new float[n];
        for (int i = 0; i < n; i++)
            real[i] = (float)Math.Cos(2.0 * Math.PI * k0 * i / n);
        var imag = new float[n];

        Fft.Forward(real, imag);

        // cos(theta) = (e^{+j theta} + e^{-j theta}) / 2，因此 X[k0] = X[n-k0] = n/2。
        real[k0].Should().BeApproximately(n / 2f, 1e-3f);
        real[n - k0].Should().BeApproximately(n / 2f, 1e-3f);
        imag[k0].Should().BeApproximately(0f, 1e-3f);
        imag[n - k0].Should().BeApproximately(0f, 1e-3f);
        for (int k = 0; k < n; k++)
        {
            if (k == k0 || k == n - k0)
                continue;
            MathF.Abs(real[k]).Should().BeLessThan(1e-3f);
            MathF.Abs(imag[k]).Should().BeLessThan(1e-3f);
        }
    }

    [Fact]
    public void Forward_Sine_ProducesNegativeImaginaryPeakAtPositiveFrequency()
    {
        const int n = 16;
        const int k0 = 3;
        var real = new float[n];
        for (int i = 0; i < n; i++)
            real[i] = (float)Math.Sin(2.0 * Math.PI * k0 * i / n);
        var imag = new float[n];

        Fft.Forward(real, imag);

        // sin(theta) = (e^{j theta} - e^{-j theta}) / (2j)，因此 X[k0] = -j*n/2，X[n-k0] = +j*n/2。
        real[k0].Should().BeApproximately(0f, 1e-3f);
        imag[k0].Should().BeApproximately(-n / 2f, 1e-3f);
        real[n - k0].Should().BeApproximately(0f, 1e-3f);
        imag[n - k0].Should().BeApproximately(n / 2f, 1e-3f);
    }

    [Fact]
    public void Forward_LengthOne_IsIdentity()
    {
        var real = new[] { 3.5f };
        var imag = new[] { -2f };

        Fft.Forward(real, imag);

        real.Should().Equal(3.5f);
        imag.Should().Equal(-2f);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(6)]
    [InlineData(12)]
    public void Forward_LengthZeroOrNotPowerOfTwo_ThrowsAndLeavesInputUnchanged(int length)
    {
        var real = new float[length];
        var imag = new float[length];
        Array.Fill(real, 1.25f);
        Array.Fill(imag, -0.5f);
        var realBefore = (float[])real.Clone();
        var imagBefore = (float[])imag.Clone();

        Action act = () => Fft.Forward(real, imag);

        act.Should().Throw<ArgumentException>();
        real.Should().Equal(realBefore);
        imag.Should().Equal(imagBefore);
    }

    [Fact]
    public void Forward_MismatchedLengths_ThrowsAndLeavesInputsUnchanged()
    {
        var real = new float[] { 1f, 2f, 3f, 4f };
        var imag = new float[8];
        Array.Fill(imag, 0.75f);
        var realBefore = (float[])real.Clone();
        var imagBefore = (float[])imag.Clone();

        Action act = () => Fft.Forward(real, imag);

        act.Should().Throw<ArgumentException>();
        real.Should().Equal(realBefore);
        imag.Should().Equal(imagBefore);
    }

    [Theory]
    [InlineData(-5, 8)]
    [InlineData(0, 8)]
    [InlineData(1, 8)]
    [InlineData(7, 8)]
    [InlineData(8, 8)]
    [InlineData(9, 16)]
    [InlineData(15, 16)]
    [InlineData(16, 16)]
    [InlineData(17, 32)]
    [InlineData(1000, 1024)]
    [InlineData(1024, 1024)]
    [InlineData(1025, 2048)]
    [InlineData(1073741824, 1073741824)]
    public void NextPow2_ReturnsSmallestPowerOfTwoAtLeastEight(int value, int expected)
    {
        Fft.NextPow2(value).Should().Be(expected);
    }

    [Theory]
    [InlineData(1073741825)]
    [InlineData(int.MaxValue)]
    public void NextPow2_AboveUpperLimit_Throws(int value)
    {
        Action act = () => Fft.NextPow2(value);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }
}
