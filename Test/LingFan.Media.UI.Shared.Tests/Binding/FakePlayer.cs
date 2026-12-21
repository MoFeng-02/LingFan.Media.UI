using LingFan.Media.Abstractions;

namespace LingFan.Media.UI.Shared.Tests;

// 假播放器：事件可手动触发，StateChanged/SubtitleReceived/VideoFrameAvailable 的订阅数可观测；
// 自定义 add/remove 让退订顺序与计数进入共享日志。FakeSession 只用于构造非空 Session。
internal sealed class FakeSession : IMediaSession
{
    public IMediaSource Source => null!;

    public MediaMetadata Metadata { get; } = new();

    public IReadOnlyList<MediaTrack> VideoTracks => Array.Empty<MediaTrack>();

    public IReadOnlyList<MediaTrack> AudioTracks => Array.Empty<MediaTrack>();

    public IReadOnlyList<MediaTrack> SubtitleTracks => Array.Empty<MediaTrack>();

    public MediaTrack? SelectedVideoTrack { get; set; }

    public MediaTrack? SelectedAudioTrack { get; set; }

    public MediaTrack? SelectedSubtitleTrack { get; set; }

    public TimeSpan Duration => TimeSpan.Zero;

    public bool IsLive => false;

    public Task CloseAsync(CancellationToken ct = default) => Task.CompletedTask;
}

internal sealed class FakePlayer : IMediaPlayer
{
    private readonly BindingTestLog? _log;
    private readonly string _label;
    private EventHandler<MediaStateChangedEventArgs>? _stateChanged;
    private EventHandler<SubtitleFrame?>? _subtitleReceived;
    private Action<VideoFrame>? _videoFrameAvailable;

    public FakePlayer(string label = "Player", BindingTestLog? log = null)
    {
        _label = label;
        _log = log;
    }

    public MediaState State { get; set; } = MediaState.Idle;

    public TimeSpan Position { get; set; }

    public TimeSpan Duration { get; set; }

    public float Volume { get; set; }

    public bool IsMuted { get; set; }

    public float PlaybackRate { get; set; } = 1f;

    public ProcessingMode Mode { get; set; }

    public IMediaSession? Session { get; set; }

    public long VideoDroppedFrames => 0;

    public int StateSubscriberCount { get; private set; }

    public int SubtitleSubscriberCount { get; private set; }

    public int FrameSubscriberCount { get; private set; }

    public event EventHandler<MediaStateChangedEventArgs> StateChanged
    {
        add
        {
            _stateChanged += value;
            StateSubscriberCount++;
            _log?.Add($"{_label}:State+=");
        }
        remove
        {
            _stateChanged -= value;
            StateSubscriberCount--;
            _log?.Add($"{_label}:State-=");
        }
    }

    public event EventHandler<SubtitleFrame?> SubtitleReceived
    {
        add
        {
            _subtitleReceived += value;
            SubtitleSubscriberCount++;
            _log?.Add($"{_label}:Subtitle+=");
        }
        remove
        {
            _subtitleReceived -= value;
            SubtitleSubscriberCount--;
            _log?.Add($"{_label}:Subtitle-=");
        }
    }

    public event Action<VideoFrame>? VideoFrameAvailable
    {
        add
        {
            _videoFrameAvailable += value;
            FrameSubscriberCount++;
            _log?.Add($"{_label}:Frame+=");
        }
        remove
        {
            _videoFrameAvailable -= value;
            FrameSubscriberCount--;
            _log?.Add($"{_label}:Frame-=");
        }
    }

    public event EventHandler<MediaErrorEventArgs>? ErrorOccurred
    {
        add { }
        remove { }
    }

    public event EventHandler<TimeSpan>? PositionChanged
    {
        add { }
        remove { }
    }

    public event Action<AudioFrame>? AudioDataAvailable
    {
        add { }
        remove { }
    }

    public void EmitState(MediaState newState)
    {
        MediaState old = State;
        State = newState;
        _stateChanged?.Invoke(this, new MediaStateChangedEventArgs(old, newState));
    }

    public void EmitSubtitle(SubtitleFrame? subtitle) => _subtitleReceived?.Invoke(this, subtitle);

    public void EmitFrame(VideoFrame frame) => _videoFrameAvailable?.Invoke(frame);

    public Task OpenAsync(IMediaSource source, CancellationToken ct = default) => Task.CompletedTask;

    public Task PlayAsync() => Task.CompletedTask;

    public Task PauseAsync() => Task.CompletedTask;

    public Task StopAsync(CancellationToken ct = default) => Task.CompletedTask;

    public Task SeekAsync(TimeSpan position, CancellationToken ct = default) => Task.CompletedTask;

    public void Dispose()
    {
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

internal static class BinderTestKit
{
    public static VideoFrame NewFrame()
    {
        var resource = new SoftwareFrameResource(2, 2, PixelFormat.BGRA32, new byte[16]);
        return new VideoFrame(2, 2, PixelFormat.BGRA32, resource, TimeSpan.Zero, TimeSpan.Zero, true);
    }
}
