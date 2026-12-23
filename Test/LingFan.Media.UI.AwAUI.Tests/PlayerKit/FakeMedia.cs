using System.Globalization;
using LingFan.Media.Abstractions;

namespace LingFan.Media.UI.AwAUI.Tests;

internal sealed class FakeMediaPlayer : IMediaPlayer
{
    private MediaState _state = MediaState.Paused;
    private TimeSpan _position;
    private TimeSpan _duration;
    private float _volume = 1f;
    private int _isMuted;
    private int _volumeWrites;
    private int _muteWrites;
    private float _playbackRate = 1f;

    internal List<string> Commands { get; } = [];
    internal TimeSpan VolumeWriteDelay { get; set; }
    internal int VolumeWrites => Volatile.Read(ref _volumeWrites);
    internal int MuteWrites => Volatile.Read(ref _muteWrites);

    public MediaState State => _state;
    public TimeSpan Position => _position;
    public TimeSpan Duration => _duration;
    public float Volume
    {
        get => Volatile.Read(ref _volume);
        set
        {
            Interlocked.Increment(ref _volumeWrites);
            TimeSpan delay = VolumeWriteDelay;
            if (delay > TimeSpan.Zero)
                Thread.Sleep(delay);
            Volatile.Write(ref _volume, value);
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
    public float PlaybackRate { get => _playbackRate; set => _playbackRate = value; }
    public ProcessingMode Mode { get; set; }
    public IMediaSession? Session => null;
    public long VideoDroppedFrames => 0;

    public event EventHandler<MediaStateChangedEventArgs>? StateChanged;
    public event EventHandler<MediaErrorEventArgs>? ErrorOccurred;
    public event EventHandler<TimeSpan>? PositionChanged;
    public event EventHandler<SubtitleFrame?>? SubtitleReceived { add { } remove { } }
    public event Action<AudioFrame>? AudioDataAvailable { add { } remove { } }
    public event Action<VideoFrame>? VideoFrameAvailable { add { } remove { } }

    internal void Initialize(
        TimeSpan duration,
        TimeSpan position,
        MediaState state = MediaState.Paused,
        float volume = 1f,
        bool muted = false,
        float playbackRate = 1f)
    {
        _duration = duration;
        _position = position;
        _volume = volume;
        _isMuted = muted ? 1 : 0;
        _playbackRate = playbackRate;
        SetState(state);
    }

    internal void Advance(TimeSpan delta)
    {
        _position += delta;
        if (_position > _duration)
            _position = _duration;
        PositionChanged?.Invoke(this, _position);
    }

    internal void SetState(MediaState state)
    {
        MediaState old = _state;
        _state = state;
        StateChanged?.Invoke(this, new MediaStateChangedEventArgs(old, state));
    }

    internal void RaiseError(string message) =>
        ErrorOccurred?.Invoke(this, new MediaErrorEventArgs(MediaErrorCode.Unknown, message));

    public Task OpenAsync(IMediaSource source, CancellationToken ct = default) => Task.CompletedTask;

    public Task PlayAsync()
    {
        Commands.Add("play");
        SetState(MediaState.Playing);
        return Task.CompletedTask;
    }

    public Task PauseAsync()
    {
        Commands.Add("pause");
        SetState(MediaState.Paused);
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken ct = default)
    {
        Commands.Add("stop");
        _position = TimeSpan.Zero;
        SetState(MediaState.Stopped);
        return Task.CompletedTask;
    }

    public Task SeekAsync(TimeSpan position, CancellationToken ct = default)
    {
        Commands.Add("seek:" + position.TotalSeconds.ToString("0.###", CultureInfo.InvariantCulture));
        _position = position;
        PositionChanged?.Invoke(this, position);
        return Task.CompletedTask;
    }

    public void Dispose()
    {
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

internal sealed class FakeBufferManager : IBufferManager
{
    public TimeSpan BufferedDuration { get; private set; }
    public long BufferedBytes { get; private set; }
    public bool IsReady => true;
    public BufferState State { get; private set; } = BufferState.Ready;
    public TimeSpan TargetDuration { get; set; } = TimeSpan.FromSeconds(300);

    public event EventHandler<BufferProgressEventArgs>? BufferProgressChanged;

    internal void SetBuffered(TimeSpan duration, long bytes = 0)
    {
        BufferedDuration = duration;
        BufferedBytes = bytes;
        BufferProgressChanged?.Invoke(this, new BufferProgressEventArgs(BufferState.Ready, duration, bytes, 0.5f));
    }

    public Task StartAsync(CancellationToken ct = default) => Task.CompletedTask;
    public void Stop() { }
    public void Clear() { BufferedDuration = TimeSpan.Zero; BufferedBytes = 0; }
}
