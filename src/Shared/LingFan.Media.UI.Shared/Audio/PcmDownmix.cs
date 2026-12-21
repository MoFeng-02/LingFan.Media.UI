using System.Runtime.InteropServices;

namespace LingFan.Media.UI.Shared;

/// <summary>
/// 交错 PCM 字节到单声道 float 采样的下混：各声道算术平均，输出归一化到 [-1, 1]。
/// </summary>
/// <remarks>
/// <para>支持 <see cref="SampleFormat.S16"/>、<see cref="SampleFormat.S32"/>、<see cref="SampleFormat.F32"/>；
/// 其它采样格式不写入目标（调用方应预先清零目标以得到静音）。</para>
/// <para>只写完整帧且不超过目标长度；输入末尾不足一帧的残留字节与目标中未被覆盖的位置保持原值。</para>
/// <para>无状态、同步、无分配；不持有输入缓冲。</para>
/// </remarks>
public static class PcmDownmix
{
    /// <summary>
    /// 将交错 PCM 字节解码为单声道下混的 float 采样。
    /// </summary>
    /// <param name="pcm">交错 PCM 字节（小端；S16 每采样 2 字节，S32 与 F32 每采样 4 字节）。</param>
    /// <param name="format">采样格式；不支持的格式不写入 <paramref name="destination"/>。</param>
    /// <param name="channels">每帧声道数；小于 1 时按单声道处理。</param>
    /// <param name="destination">
    /// 接收单声道采样的目标；最多写入 <c>min(destination.Length, 完整帧数)</c> 个采样。
    /// </param>
    public static void DecodeToMonoFloat(ReadOnlySpan<byte> pcm, SampleFormat format, int channels, Span<float> destination)
    {
        if (channels <= 0)
            channels = 1;

        switch (format)
        {
            case SampleFormat.S16:
            {
                ReadOnlySpan<short> s = MemoryMarshal.Cast<byte, short>(pcm);
                int frameCount = s.Length / channels;
                for (int i = 0; i < destination.Length && i < frameCount; i++)
                {
                    long acc = 0;
                    for (int c = 0; c < channels; c++)
                        acc += s[i * channels + c];
                    destination[i] = (acc / (float)channels) / 32768f;
                }
                break;
            }
            case SampleFormat.S32:
            {
                ReadOnlySpan<int> s = MemoryMarshal.Cast<byte, int>(pcm);
                int frameCount = s.Length / channels;
                for (int i = 0; i < destination.Length && i < frameCount; i++)
                {
                    long acc = 0;
                    for (int c = 0; c < channels; c++)
                        acc += s[i * channels + c];
                    destination[i] = (acc / (float)channels) / 2147483648f;
                }
                break;
            }
            case SampleFormat.F32:
            {
                ReadOnlySpan<float> s = MemoryMarshal.Cast<byte, float>(pcm);
                int frameCount = s.Length / channels;
                for (int i = 0; i < destination.Length && i < frameCount; i++)
                {
                    float acc = 0f;
                    for (int c = 0; c < channels; c++)
                        acc += s[i * channels + c];
                    destination[i] = acc / channels;
                }
                break;
            }
            default:
                // 未知格式：不写入目标（目标保持调用方传入的值，预先清零即静音）。
                break;
        }
    }
}
