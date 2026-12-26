using AwAUI.Platform;
using AwAUI.UI;

namespace LingFan.Media.UI.AwAUI;

/// <summary>
/// 播放块：可播放区域 + 当前集标题层 + 控制坞；支持叠加弹幕层与播放栏 / 弹幕栏切换。
/// </summary>
/// <remarks>
/// <para>控件只提供界面与交互状态，不内置分集、海报或文案；通过 <see cref="Content"/> 与
/// <see cref="Settings"/> 注入内容与选项，未提供分集时不渲染任何界面。</para>
/// <para>进度、时长、播放状态、音量与倍速来自 <see cref="Player"/>（IMediaPlayer）的事件与命令；
/// 缓冲进度来自 <see cref="Buffer"/>（IBufferManager）的已缓冲时长与变更事件。</para>
/// <para>传入 <see cref="Danmaku"/> 后，播放栏出现“弹幕”按钮；点击后整个控制坞切换为弹幕栏，
/// 弹幕层始终叠加在舞台上并跟随播放暂停状态。</para>
/// </remarks>
public sealed partial class VideoViewPlayer : Component
{
    private readonly PlayerController _player = new();
    private readonly State<bool> _danmakuBarOpen = new(false);
    private readonly State<double?> _dragRatio = new((double?)null);
    private readonly State<double?> _hoverRatio = new((double?)null);
    private readonly Ref<Element> _stageRef = new();
    private readonly Ref<Element> _deckRef = new();
    private readonly Ref<Element> _moreButtonRef = new();
    private readonly Ref<Element> _scrubRef = new();
    private readonly Ref<Element> _volumeSliderRef = new();
    private DanmakuController? _attachedDanmaku;
    private long _activeScrubPointer = PlayerDefaults.NoPointerId;
    private long _volumePointer = PlayerDefaults.NoPointerId;
    private bool _suppressStageClick;
    /// <inheritdoc/>
    protected override void OnMount()
    {
        base.OnMount();
        if (Root is not { } root)
            return;
        if (root.Clock is { } clock)
            _player.AttachClock(clock);
        _volumeWriter.WriteFailed -= OnVolumeWriteFailed;
        _volumeWriter.WriteFailed += OnVolumeWriteFailed;
        AttachChrome(root);
        AttachDanmaku(Danmaku, root);
        AttachPlayer(Player, root);
        AttachBuffer(Buffer, root);
        root.Input.PreviewKeyDown += OnPreviewKeyDown;
        root.Input.PreviewPointerDown += OnPreviewPointerDown;
        OnPlaybackStateChanged();
    }

    /// <inheritdoc/>
    protected override void OnUnmount()
    {
        _volumeWriter.WriteFailed -= OnVolumeWriteFailed;
        if (Root is { } root)
        {
            root.Input.PreviewKeyDown -= OnPreviewKeyDown;
            root.Input.PreviewPointerDown -= OnPreviewPointerDown;
            if (_attachedDanmaku is not null && root.Clock is { } clock)
            {
                _attachedDanmaku.Detach(clock);
                _attachedDanmaku = null;
            }
        }
        DetachMedia();
        DetachChrome();
        _player.Detach();
        base.OnUnmount();
    }

    /// <inheritdoc/>
    protected override Node Build()
    {
        if (_content is not { } content || content.Episodes.Count == 0 || !_player.HasEpisodes)
            return new Div();

        PlayerController player = _player;
        DanmakuController? danmaku = Danmaku;
        bool playing = player.IsPlaying.Value;
        bool danmakuMode = danmaku is not null && _danmakuBarOpen.Value;
        PlayerEpisode episode = player.Episode;

        var root = new Div
        {
            Id = "player",
            Class = "lf-player",
            BindClass = BuildPlayerClass,
            OnPointerMove = OnPointerMoveActivity,
            OnPointerEnter = OnPointerEnterActivity,
            OnPointerDownCapture = OnPointerDownActivity,
            OnWheel = OnWheelActivity,
            OnClick = OnRootClickActivity,
        };
        string series = string.IsNullOrWhiteSpace(content.SeriesTitle) ? string.Empty : content.SeriesTitle + " ";
        root.AriaLabel = Localization.PlayerAria(series, episode);
        root.Attributes["data-playing"] = playing ? "true" : "false";
        root.Attributes["data-episode"] = episode.Number;
        root.Attributes["data-danmaku"] = danmaku is null ? null : "true";
        root.Children.Add(BuildStage(danmaku, playing, content));
        root.Children.Add(BuildConsole(content, danmaku, danmakuMode, episode));
        return root;
    }

    private void AttachDanmaku(DanmakuController? next, UIRoot root)
    {
        if (ReferenceEquals(_attachedDanmaku, next))
            return;
        if (_attachedDanmaku is not null && root.Clock is { } previousClock)
            _attachedDanmaku.Detach(previousClock);
        _attachedDanmaku = next;
        if (next is null)
            return;
        if (root.Clock is { } clock)
            next.Attach(clock);
        next.PrefersReducedMotion = root.Platform.Get<IReducedMotionPreference>()?.PrefersReducedMotion ?? false;
    }

    private void PrevEpisode() => SelectEpisode(_player.EpisodeIndex.Value - 1);

    private void NextEpisode() => SelectEpisode(_player.EpisodeIndex.Value + 1);

    private void SelectEpisode(int index)
    {
        if (index < 0 || index >= _player.EpisodeCount)
            return;
        _player.SetEpisode(index);
        EpisodeSelected?.Invoke(_player.Episode);
    }

    private void OnStageClick()
    {
        if (_suppressStageClick)
        {
            _suppressStageClick = false;
            return;
        }
        if (_danmakuBarOpen.Peek())
        {
            CloseDanmakuBar();
            return;
        }
        if (_chromeHidden.Peek())
        {
            OnUserActivity();
            return;
        }
        if (_touchUi.Peek() && _player.IsPlaying.Peek())
        {
            HideChromeNow();
            return;
        }
        TogglePlayback();
        OnUserActivity();
    }

    private void OpenDanmakuBar()
    {
        _player.SetTrayOpen(false);
        _danmakuBarOpen.Value = true;
        DanmakuController? controller = Danmaku;
        if (controller is not null && Root is { } root)
            root.RequestAfterLayout(() => controller.InputRef.Current?.Focus());
        OnUserActivity();
    }

    private void CloseDanmakuBar()
    {
        _danmakuBarOpen.Value = false;
        Danmaku?.SetSettingsOpen(false);
        OnUserActivity();
    }

    private void OnPreviewPointerDown(PointerEvent e)
    {
        DanmakuController? controller = Danmaku;
        if (controller is null)
            return;
        Element? target = e.Target;

        if (_danmakuBarOpen.Peek())
        {
            if (PlayerKitNodes.IsInside(target, _deckRef.Current))
            {
                if (controller.SettingsOpen.Peek() &&
                    !PlayerKitNodes.IsInside(target, controller.SettingsPanelRef.Current) &&
                    !PlayerKitNodes.IsInside(target, controller.SettingsButtonRef.Current))
                {
                    controller.SetSettingsOpen(false);
                }
                return;
            }

            CloseDanmakuBar();
            _suppressStageClick = PlayerKitNodes.IsInside(target, _stageRef.Current) &&
                !PlayerKitNodes.IsButtonTarget(target) &&
                !PlayerKitNodes.IsEditableTarget(target);
            return;
        }

        if (controller.SettingsOpen.Peek() &&
            !PlayerKitNodes.IsInside(target, controller.SettingsPanelRef.Current) &&
            !PlayerKitNodes.IsInside(target, controller.SettingsButtonRef.Current))
        {
            controller.SetSettingsOpen(false);
        }
    }

    private void OnPreviewKeyDown(KeyEvent e)
    {
        HandlePreviewKey(e);
        OnUserActivity();
    }

    private void HandlePreviewKey(KeyEvent e)
    {
        if (e.DefaultPrevented)
            return;

        if (e.Modifiers.HasFlag(KeyModifiers.Control) || e.Modifiers.HasFlag(KeyModifiers.Meta) || e.Modifiers.HasFlag(KeyModifiers.Alt))
            return;

        if (e.Key == KeyValues.Escape)
        {
            HandleEscape(e);
            return;
        }

        if (PlayerKitNodes.IsEditableTarget(e.Target))
            return;

        if (e.PhysicalKey == PhysicalKey.Space || e.Key == KeyValues.Space)
        {
            if (PlayerKitNodes.IsButtonTarget(e.Target))
                return;
            e.PreventDefault();
            TogglePlayback();
            return;
        }

        if (e.Key == "ArrowLeft" || e.Key == "ArrowRight")
        {
            if (PlayerKitNodes.IsInside(e.Target, _scrubRef.Current))
                return;
            e.PreventDefault();
            if (e.Key == "ArrowLeft")
                RewindPlayback();
            else
                ForwardPlayback();
            return;
        }

        if (e.Key == "m" || e.Key == "M")
        {
            e.PreventDefault();
            ToggleMutePlayback();
        }
    }

    private void HandleEscape(KeyEvent e)
    {
        DanmakuController? controller = Danmaku;
        if (controller is not null && controller.SettingsOpen.Peek())
        {
            controller.SetSettingsOpen(false);
            controller.SettingsButtonRef.Current?.Focus();
            e.PreventDefault();
            e.StopPropagation();
            return;
        }
        if (_danmakuBarOpen.Peek())
        {
            CloseDanmakuBar();
            e.PreventDefault();
            return;
        }
        if (_player.IsTrayOpen.Peek())
        {
            _player.SetTrayOpen(false);
            _moreButtonRef.Current?.Focus();
            e.PreventDefault();
        }
    }

    private void ToggleTray()
    {
        _player.ToggleTray();
        OnUserActivity();
    }
}
