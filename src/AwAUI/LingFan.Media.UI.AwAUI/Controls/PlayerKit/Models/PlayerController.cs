using AwAUI.UI;

namespace LingFan.Media.UI.AwAUI;

/// <summary>
/// 播放块的界面状态：分集、进度、音量、倍速、选项与提示条。
/// </summary>
/// <remarks>
/// 内容与选项由宿主通过 <see cref="Configure"/> 注入，播放进度、时长、音量与播放速率由
/// <see cref="IMediaPlayer"/> 事件同步；缓存进度由 <see cref="IBufferManager"/> 事件同步。
/// 控制器不运行任何模拟播放时钟。
/// </remarks>
internal sealed class PlayerController
{
    private readonly List<PlayerEpisode> _episodes = [];
    private readonly List<PlayerChapter> _chapters = [];
    private readonly List<double> _speedSteps = [];
    private readonly List<string> _qualityOptions = [];
    private readonly List<string> _aspectOptions = [];

    private UIClock? _clock;
    private IDisposable? _toastTimer;
    private double _restoreVolume = PlayerDefaults.DefaultVolume;

    internal State<int> EpisodeIndex { get; } = new(0);
    internal State<double> Position { get; } = new(0);
    internal State<double> Duration { get; } = new(0);
    internal State<double> BufferedDuration { get; } = new(0);
    internal State<MediaState> PlaybackState { get; } = new(MediaState.Idle);
    internal State<bool> IsPlaying { get; } = new(false);
    internal State<bool> IsTrayOpen { get; } = new(false);
    internal State<double> Speed { get; } = new(PlayerDefaults.DefaultPlaybackRate);
    internal State<int> QualityIndex { get; } = new(0);
    internal State<int> AspectIndex { get; } = new(0);
    internal State<double> Volume { get; } = new(PlayerDefaults.DefaultVolume);
    internal State<bool> IsMuted { get; } = new(false);
    internal State<string?> Toast { get; } = new((string?)null);

    internal IReadOnlyList<double> SpeedSteps => _speedSteps;
    internal IReadOnlyList<string> QualityOptions => _qualityOptions;
    internal IReadOnlyList<string> AspectOptions => _aspectOptions;
    internal IReadOnlyList<PlayerChapter> Chapters => _chapters;
    internal PlayerLocalization Localization { get; set; } = PlayerLocalization.Default;

    internal bool HasEpisodes => _episodes.Count > 0;
    internal int EpisodeCount => _episodes.Count;

    internal PlayerEpisode Episode => HasEpisodes
        ? _episodes[Math.Clamp(EpisodeIndex.Value, 0, _episodes.Count - 1)]
        : new PlayerEpisode(string.Empty, string.Empty);

    internal bool CanPrev => EpisodeIndex.Value > 0;

    internal bool CanNext => EpisodeIndex.Value < _episodes.Count - 1;

    internal bool Muted => IsMuted.Value || Volume.Value <= PlayerDefaults.MuteThreshold;

    internal double ProgressRatio => Duration.Value > 0
        ? PlayerDefaults.Clamp(Position.Value / Duration.Value, 0, 1)
        : 0;

    internal double BufferRatio => Duration.Value > 0
        ? Math.Min(1, Math.Max(ProgressRatio, (Position.Value + BufferedDuration.Value) / Duration.Value))
        : 0;

    internal PlayerChapterInfo Chapter =>
        PlayerDefaults.ChapterAt(_chapters, Position.Value, Duration.Value, Localization);

    internal string SpeedLabel => Localization.SpeedValue(Speed.Value);
    internal string QualityLabel => OptionAt(_qualityOptions, QualityIndex.Value);
    internal string AspectLabel => OptionAt(_aspectOptions, AspectIndex.Value);

    internal void Configure(PlayerContent? content, PlayerSettings? settings)
    {
        settings ??= new PlayerSettings();
        _episodes.Clear();
        if (content is not null)
            _episodes.AddRange(content.Episodes);
        _chapters.Clear();
        if (content is not null)
            _chapters.AddRange(content.Chapters);

        _speedSteps.Clear();
        foreach (double step in settings.SpeedSteps)
        {
            if (step > 0 && double.IsFinite(step))
                _speedSteps.Add(step);
        }
        if (_speedSteps.Count == 0)
            _speedSteps.Add(PlayerDefaults.DefaultPlaybackRate);

        CopyOptions(_qualityOptions, settings.QualityOptions);
        CopyOptions(_aspectOptions, settings.AspectOptions);

        EpisodeIndex.Value = _episodes.Count == 0
            ? 0
            : Math.Clamp(settings.InitialEpisodeIndex, 0, _episodes.Count - 1);
        Position.Value = 0;
        Duration.Value = 0;
        BufferedDuration.Value = 0;
        PlaybackState.Value = MediaState.Idle;
        IsPlaying.Value = false;
        IsTrayOpen.Value = false;
        Speed.Value = _speedSteps.Contains(PlayerDefaults.DefaultPlaybackRate)
            ? PlayerDefaults.DefaultPlaybackRate
            : _speedSteps[0];
        QualityIndex.Value = 0;
        AspectIndex.Value = 0;
        Volume.Value = PlayerDefaults.DefaultVolume;
        IsMuted.Value = false;
        Toast.Value = null;
    }

    internal void AttachClock(UIClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        _clock = clock;
    }

    internal void Detach()
    {
        _toastTimer?.Dispose();
        _toastTimer = null;
        _clock = null;
    }

    internal void SetPositionSeconds(double seconds)
    {
        double duration = Duration.Value;
        Position.Value = duration > 0
            ? PlayerDefaults.Clamp(seconds, 0, duration)
            : Math.Max(0, seconds);
    }

    internal void SetDurationSeconds(double seconds)
    {
        double duration = Math.Max(0, seconds);
        Duration.Value = duration;
        if (Position.Value > duration)
            Position.Value = duration;
    }

    internal void SetBufferedSeconds(double seconds) => BufferedDuration.Value = Math.Max(0, seconds);

    internal void SetPlaybackState(MediaState state)
    {
        PlaybackState.Value = state;
        IsPlaying.Value = state == MediaState.Playing;
        if (state == MediaState.Ended && Duration.Value > 0)
            Position.Value = Duration.Value;
    }

    internal void ApplyVolume(float volume, bool muted)
    {
        double value = PlayerDefaults.Clamp(volume, 0, 1);
        Volume.Value = value;
        IsMuted.Value = muted;
        if (value > PlayerDefaults.MuteThreshold)
            _restoreVolume = value;
    }

    internal void SetVolumeState(double value, bool muted)
    {
        Volume.Value = PlayerDefaults.Clamp(value, 0, 1);
        IsMuted.Value = muted;
        if (Volume.Value > PlayerDefaults.MuteThreshold)
            _restoreVolume = Volume.Value;
    }

    internal void SetMuted(bool muted) => IsMuted.Value = muted;

    internal double RestoreVolume => _restoreVolume;

    internal void ApplyPlaybackRate(float rate)
    {
        if (rate > 0 && float.IsFinite(rate))
            Speed.Value = rate;
    }

    internal void SetSpeedValue(double value)
    {
        Speed.Value = value;
        ShowToast(Localization.SpeedToast(value));
    }

    internal void CycleSpeed()
    {
        if (_speedSteps.Count == 0)
            return;
        int index = _speedSteps.IndexOf(Speed.Value);
        SetSpeedValue(_speedSteps[(index + 1) % _speedSteps.Count]);
    }

    internal void CycleQuality()
    {
        if (_qualityOptions.Count == 0)
            return;
        SetQuality((QualityIndex.Value + 1) % _qualityOptions.Count);
    }

    internal void SetQuality(int index)
    {
        if (index < 0 || index >= _qualityOptions.Count)
            return;
        QualityIndex.Value = index;
        ShowToast(Localization.QualityToast(_qualityOptions[index]));
    }

    internal void CycleAspect()
    {
        if (_aspectOptions.Count == 0)
            return;
        SetAspect((AspectIndex.Value + 1) % _aspectOptions.Count);
    }

    internal void SetAspect(int index)
    {
        if (index < 0 || index >= _aspectOptions.Count)
            return;
        AspectIndex.Value = index;
        ShowToast(Localization.AspectToast(_aspectOptions[index]));
    }

    internal void PrevEpisode() => SetEpisode(EpisodeIndex.Value - 1);

    internal void NextEpisode() => SetEpisode(EpisodeIndex.Value + 1);

    internal void SetEpisode(int index)
    {
        if (index < 0 || index >= _episodes.Count)
            return;
        EpisodeIndex.Value = index;
        ShowToast(Localization.EpisodeMeta(Episode));
    }

    internal void SetTrayOpen(bool open) => IsTrayOpen.Value = open;

    internal void ToggleTray() => IsTrayOpen.Value = !IsTrayOpen.Value;

    internal void ShowToast(string message)
    {
        Toast.Value = message;
        _toastTimer?.Dispose();
        _toastTimer = null;
        if (_clock is null)
            return;
        _toastTimer = _clock.Schedule(TimeSpan.FromMilliseconds(PlayerDefaults.ToastDurationMs), () =>
        {
            _toastTimer = null;
            Toast.Value = null;
        });
    }

    private static void CopyOptions(List<string> target, IReadOnlyList<string> source)
    {
        target.Clear();
        foreach (string value in source)
        {
            if (!string.IsNullOrWhiteSpace(value))
                target.Add(value);
        }
    }

    private static string OptionAt(IReadOnlyList<string> options, int index) =>
        options.Count == 0 ? string.Empty : options[Math.Clamp(index, 0, options.Count - 1)];
}
