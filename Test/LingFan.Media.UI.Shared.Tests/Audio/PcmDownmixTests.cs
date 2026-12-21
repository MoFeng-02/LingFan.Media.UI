using System.Buffers.Binary;
using LingFan.Media.Abstractions;

namespace LingFan.Media.UI.Shared.Tests;

// 判据：各采样格式按满量程归一化并取声道算术平均（S16 / 32768，S32 / 2147483648，F32 原值）；
// 只写完整帧且不超过目标长度；未覆盖位置与不支持的格式保持原值（哨兵校验）。
public class PcmDownmixTests
{
    private static byte[] S16(params short[] samples)
    {
        var bytes = new byte[samples.Length * 2];
        for (int i = 0; i < samples.Length; i++)
            BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(i * 2), samples[i]);
        return bytes;
    }

    private static byte[] S32(params int[] samples)
    {
        var bytes = new byte[samples.Length * 4];
        for (int i = 0; i < samples.Length; i++)
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(i * 4), samples[i]);
        return bytes;
    }

    private static byte[] F32(params float[] samples)
    {
        var bytes = new byte[samples.Length * 4];
        for (int i = 0; i < samples.Length; i++)
            BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(i * 4), samples[i]);
        return bytes;
    }

    [Fact]
    public void S16_Mono_NormalizesByFullScale()
    {
        var dest = new float[4];

        PcmDownmix.DecodeToMonoFloat(S16(0, 16384, -16384, -32768), SampleFormat.S16, 1, dest);

        dest.Should().Equal(0f, 0.5f, -0.5f, -1f);
    }

    [Fact]
    public void S16_Stereo_AveragesChannelsInFloatingPoint()
    {
        var dest = new float[3];

        PcmDownmix.DecodeToMonoFloat(S16(16384, 0, -32768, -32768, 32767, 32767), SampleFormat.S16, 2, dest);

        dest[0].Should().Be(0.25f);
        dest[1].Should().Be(-1f);
        dest[2].Should().Be(32767f / 32768f);
    }

    [Fact]
    public void S32_Stereo_AveragesWithoutIntegerOverflow()
    {
        var dest = new float[3];

        PcmDownmix.DecodeToMonoFloat(
            S32(1073741824, 0, int.MinValue, int.MinValue, 536870912, 0), SampleFormat.S32, 2, dest);

        dest[0].Should().Be(0.25f);
        dest[1].Should().Be(-1f);
        dest[2].Should().Be(0.125f);
    }

    [Fact]
    public void S32_Mono_NormalizesByFullScale()
    {
        var dest = new float[3];

        PcmDownmix.DecodeToMonoFloat(S32(0, 1073741824, int.MinValue), SampleFormat.S32, 1, dest);

        dest.Should().Equal(0f, 0.5f, -1f);
    }

    [Fact]
    public void F32_Stereo_AveragesChannels()
    {
        var dest = new float[2];

        PcmDownmix.DecodeToMonoFloat(F32(0.5f, -0.25f, 1f, 0f), SampleFormat.F32, 2, dest);

        dest.Should().Equal(0.125f, 0.5f);
    }

    [Fact]
    public void F32_Mono_PassesSamplesThrough()
    {
        var dest = new float[3];

        PcmDownmix.DecodeToMonoFloat(F32(-1f, 0f, 0.75f), SampleFormat.F32, 1, dest);

        dest.Should().Equal(-1f, 0f, 0.75f);
    }

    [Fact]
    public void FourChannels_AveragesEveryChannel()
    {
        var dest = new float[1];

        PcmDownmix.DecodeToMonoFloat(F32(0.25f, -0.5f, 0.75f, 0.5f), SampleFormat.F32, 4, dest);

        dest[0].Should().Be(0.25f);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void NonPositiveChannels_IsTreatedAsMono(int channels)
    {
        var dest = new float[3];

        PcmDownmix.DecodeToMonoFloat(S16(16384, -16384, 0), SampleFormat.S16, channels, dest);

        dest.Should().Equal(0.5f, -0.5f, 0f);
    }

    [Fact]
    public void DestinationShorterThanFrames_WritesOnlyDestinationLength()
    {
        var dest = new float[1];

        PcmDownmix.DecodeToMonoFloat(S16(16384, 0, -16384, 0), SampleFormat.S16, 2, dest);

        dest.Should().Equal(0.25f);
    }

    [Fact]
    public void TrailingPartialFrame_LeavesRestOfDestinationUntouched()
    {
        // S16 双声道：3 个采样（6 字节）= 1 个完整帧 + 半个帧；目标后两项保持哨兵。
        var dest = new[] { -7f, -7f, -7f };

        PcmDownmix.DecodeToMonoFloat(S16(16384, 0, 8192), SampleFormat.S16, 2, dest);

        dest[0].Should().Be(0.25f);
        dest[1].Should().Be(-7f);
        dest[2].Should().Be(-7f);
    }

    [Fact]
    public void TrailingBytesShorterThanOneSample_AreIgnored()
    {
        // S16 单声道：7 字节 = 3 个完整采样 + 1 个残留字节。
        var pcm = S16(16384, -16384, 32767).Concat(new byte[] { 0xFF }).ToArray();
        var dest = new[] { -7f, -7f, -7f, -7f };

        PcmDownmix.DecodeToMonoFloat(pcm, SampleFormat.S16, 1, dest);

        dest[0].Should().Be(0.5f);
        dest[1].Should().Be(-0.5f);
        dest[2].Should().Be(32767f / 32768f);
        dest[3].Should().Be(-7f);
    }

    [Fact]
    public void S32AndF32_TrailingPartialSample_IsIgnored()
    {
        // 6 字节 = 1 个 32 位采样 + 2 个残留字节。
        var s32 = S32(1073741824).Concat(new byte[] { 0x01, 0x02 }).ToArray();
        var dest32 = new[] { -7f, -7f };

        PcmDownmix.DecodeToMonoFloat(s32, SampleFormat.S32, 1, dest32);

        dest32.Should().Equal(0.5f, -7f);

        var f32 = F32(0.5f).Concat(new byte[] { 0x01, 0x02 }).ToArray();
        var destFloat = new[] { -7f, -7f };

        PcmDownmix.DecodeToMonoFloat(f32, SampleFormat.F32, 1, destFloat);

        destFloat.Should().Equal(0.5f, -7f);
    }

    [Fact]
    public void UnknownFormat_LeavesDestinationUntouched()
    {
        var dest = new[] { -7f, -7f };

        PcmDownmix.DecodeToMonoFloat(S16(16384, 0), (SampleFormat)99, 1, dest);

        dest.Should().Equal(-7f, -7f);
    }

    [Fact]
    public void EmptyInput_LeavesDestinationUntouched()
    {
        var dest = new[] { -7f, -7f };

        PcmDownmix.DecodeToMonoFloat([], SampleFormat.S16, 2, dest);

        dest.Should().Equal(-7f, -7f);
    }

    [Fact]
    public void EmptyDestination_IsNoOp()
    {
        PcmDownmix.DecodeToMonoFloat(S16(16384, 0), SampleFormat.S16, 1, []);
    }
}
