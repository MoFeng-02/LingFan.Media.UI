using System;

namespace LingFan.Media.UI.Avalonia;

// AudioVisualizer 的模拟波形段（部分类，由 AudioVisualizer.cs 按职责拆分，编译期等价）：
// 未订阅播放器音频数据时的回退数据。真实 PCM 下混与 FFT 由 Shared 提供。
public sealed partial class AudioVisualizer
{
    private float[] GenerateSimulatedWaveform(int count)
    {
        var data = new float[count];
        for (var i = 0; i < count; i++)
        {
            data[i] = (float)(_random.NextDouble() * 2 - 1) * 0.5f;
        }
        return data;
    }
}
