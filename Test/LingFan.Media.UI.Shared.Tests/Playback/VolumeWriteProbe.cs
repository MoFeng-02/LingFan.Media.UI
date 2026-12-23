using LingFan.Media.Abstractions;

namespace LingFan.Media.UI.Shared.Tests;

internal sealed class VolumeWriteProbe : IMediaPlayer
{
    private readonly object _recordGate = new();
    private readonly List<float> _volumeWrites = [];
    private float _volume;
    private int _isMuted;
    private int _muteWrites;

    internal ManualResetEventSlim? VolumeGate { get; set; }

    internal ManualResetEventSlim VolumeWriteStarted { get; } = new(false);

    internal Exception? VolumeFailure { get; set; }

    internal float FailureVolume { get; set; }

    internal int IsMutedWrites => Volatile.Read(ref _muteWrites);

    internal float[] VolumeWrites
    {
        get
        {
            lock (_recordGate)
                return [.. _volumeWrites];
        }
    }

    public MediaState State { get; set; } = MediaState.Paused;

    public TimeSpan Position { get; set; }

    public TimeSpan Duration { get; set; }

    public float Volume
    {
        get
        {
            lock (_recordGate)
                return _volume;
        }
        set
        {
            VolumeWriteStarted.Set();
            if (VolumeGate is { } gate && !gate.Wait(TimeSpan.FromSeconds(3)))
                throw new TimeoutException("音量写入门未在测试时限内释放。");
            if (VolumeFailure is { } failure && value == FailureVolume)
                throw failure;
            lock (_recordGate)
            {
                _volume = value;
                _volumeWrites.Add(value);
            }
        }
    }

    public bool IsMuted
    {
        get => Volatile.Read(ref _isMuted) != 0;
        set
        {
            Interlocked.Increment(ref _muteWrites);
            Volatile.Write(ref _isMuted, value ? 1 : 0);
        }
    }

    public float PlaybackRate { get; set; } = 1f;

    public ProcessingMode Mode { get; set; }

    public IMediaSession? Session => null;

    public long VideoDroppedFrames => 0;

    public event EventHandler<MediaStateChangedEventArgs>? StateChanged { add { } remove { } }
    public event EventHandler<MediaErrorEventArgs>? ErrorOccurred { add { } remove { } }
    public event EventHandler<TimeSpan>? PositionChanged { add { } remove { } }
    public event EventHandler<SubtitleFrame?>? SubtitleReceived { add { } remove { } }
    public event Action<AudioFrame>? AudioDataAvailable { add { } remove { } }
    public event Action<VideoFrame>? VideoFrameAvailable { add { } remove { } }

    public Task OpenAsync(IMediaSource source, CancellationToken ct = default) => Task.CompletedTask;
    public Task PlayAsync() => Task.CompletedTask;
    public Task PauseAsync() => Task.CompletedTask;
    public Task StopAsync(CancellationToken ct = default) => Task.CompletedTask;
    public Task SeekAsync(TimeSpan position, CancellationToken ct = default) => Task.CompletedTask;
    public void Dispose() { }
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
