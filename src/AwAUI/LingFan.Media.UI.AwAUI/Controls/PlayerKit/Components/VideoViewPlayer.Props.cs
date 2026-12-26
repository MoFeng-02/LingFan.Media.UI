using AwAUI.Platform;
using AwAUI.UI;

namespace LingFan.Media.UI.AwAUI;

public sealed partial class VideoViewPlayer
{
    private PlayerContent? _content;
    private PlayerSettings? _settings;
    private DanmakuController? _danmaku;
    private IMediaPlayer? _mediaPlayer;
    private IBufferManager? _bufferManager;
    private Func<Node>? _stageFactory;
    private Action<PlayerEpisode>? _episodeSelected;
    private PlayerLocalization _localization = PlayerLocalization.Default;

    /// <summary>播放内容（分集、章节、海报与展示文案）；未提供或分集为空时不渲染界面。</summary>
    public PlayerContent? Content
    {
        get => _content;
        set
        {
            if (ReferenceEquals(_content, value))
                return;
            _content = value;
            _player.Configure(_content, _settings);
        }
    }

    /// <summary>播放选项与初始状态；不提供时使用通用默认值。</summary>
    public PlayerSettings? Settings
    {
        get => _settings;
        set
        {
            if (ReferenceEquals(_settings, value))
                return;
            _settings = value;
            _player.Configure(_content, _settings);
        }
    }

    /// <summary>可选的弹幕控制器；设置后舞台叠加弹幕层，播放栏出现“弹幕”按钮并可切换为弹幕栏。</summary>
    public DanmakuController? Danmaku
    {
        get => _danmaku;
        set
        {
            if (ReferenceEquals(_danmaku, value))
                return;
            bool hadDanmaku = _danmaku is not null;
            _danmaku = value;
            if (hadDanmaku != (value is not null))
                _danmakuBarOpen.Value = false;
            if (IsMounted && Root is { } root)
                AttachDanmaku(value, root);
        }
    }

    /// <summary>真实媒体播放器；进度、时长、状态、音量、静音与倍速都绑定到它的属性、事件和命令。</summary>
    public IMediaPlayer? Player
    {
        get => _mediaPlayer;
        set
        {
            if (ReferenceEquals(_mediaPlayer, value))
                return;
            _mediaPlayer = value;
            if (IsMounted && Root is { } root)
                AttachPlayer(value, root);
        }
    }

    /// <summary>缓冲管理器；用于读取已缓冲时长并订阅缓冲进度变更，为空时不显示缓冲区间。</summary>
    public IBufferManager? Buffer
    {
        get => _bufferManager;
        set
        {
            if (ReferenceEquals(_bufferManager, value))
                return;
            _bufferManager = value;
            if (IsMounted && Root is { } root)
                AttachBuffer(value, root);
        }
    }

    /// <summary>播放器与弹幕控件的界面文案表；默认简体中文，可在挂载前替换为其它语言。</summary>
    public PlayerLocalization Localization
    {
        get => _localization;
        set
        {
            PlayerLocalization next = value ?? PlayerLocalization.Default;
            if (ReferenceEquals(_localization, next))
                return;
            _localization = next;
            _player.Localization = next;
        }
    }

    /// <summary>可选的自定义舞台内容工厂（例如返回绑定了播放器的 VideoView）；为空时使用 <see cref="PlayerContent.Poster"/>。</summary>
    public Func<Node>? StageFactory
    {
        get => _stageFactory;
        set => _stageFactory = value;
    }

    /// <summary>切换分集时触发；宿主可在此打开该分集对应的媒体源。</summary>
    public Action<PlayerEpisode>? EpisodeSelected
    {
        get => _episodeSelected;
        set => _episodeSelected = value;
    }

    /// <summary>播放中无操作时是否自动隐藏控件层（只保留媒体画面），默认开启。</summary>
    public bool AutoHideChrome { get; set; } = true;

    /// <summary>自动隐藏延迟；为 null 时桌面指针 2 秒、触摸主指针 3 秒。</summary>
    public TimeSpan? AutoHideDelay { get; set; }

    /// <summary>自动隐藏时是否保留弹幕层可见；默认隐藏（只保留媒体画面）。</summary>
    public bool KeepDanmakuWhenIdle { get; set; }

    /// <inheritdoc/>
    protected override string? GlobalStyleSheet => PlayerKitResources.StyleSheet;

    /// <inheritdoc/>
    protected override bool PropsEqual(Component other) =>
        other is VideoViewPlayer player &&
        ReferenceEquals(player._content, _content) &&
        ReferenceEquals(player._settings, _settings) &&
        ReferenceEquals(player._danmaku, _danmaku) &&
        ReferenceEquals(player._mediaPlayer, _mediaPlayer) &&
        ReferenceEquals(player._bufferManager, _bufferManager) &&
        ReferenceEquals(player._stageFactory, _stageFactory) &&
        ReferenceEquals(player._episodeSelected, _episodeSelected) &&
        ReferenceEquals(player._localization, _localization) &&
        player.AutoHideChrome == AutoHideChrome &&
        player.AutoHideDelay == AutoHideDelay &&
        player.KeepDanmakuWhenIdle == KeepDanmakuWhenIdle;

    /// <inheritdoc/>
    protected override void AdoptProps(Component other)
    {
        var player = (VideoViewPlayer)other;
        Content = player.Content;
        Settings = player.Settings;
        Danmaku = player.Danmaku;
        Player = player.Player;
        Buffer = player.Buffer;
        StageFactory = player.StageFactory;
        EpisodeSelected = player.EpisodeSelected;
        Localization = player.Localization;
        AutoHideChrome = player.AutoHideChrome;
        AutoHideDelay = player.AutoHideDelay;
        KeepDanmakuWhenIdle = player.KeepDanmakuWhenIdle;
        if (IsMounted)
            OnChromeOptionsChanged();
    }

}
