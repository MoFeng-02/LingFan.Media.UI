using System.Globalization;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.UI;

namespace LingFan.Media.UI.AwAUI;
public sealed partial class VideoViewPlayer
{
    private Div BuildTray()
    {
        bool open = _player.IsTrayOpen.Value;
        var tray = new Div { Id = "tray", Class = "lf-tray" };
        tray.Attributes["data-open"] = open ? "true" : "false";
        var clip = new Div { Class = "lf-tray__clip" };
        tray.Children.Add(clip);
        if (!open)
            return tray;
        var panel = new Div { Class = "lf-tray__panel" };
        int groups = 0;
        int speedIndex = 0;
        for (int index = 0; index < _player.SpeedSteps.Count; index++)
        {
            if (_player.SpeedSteps[index] == _player.Speed.Value)
                speedIndex = index;
        }
        panel.Children.Add(BuildOptionGroup(
            "倍速", "lf-option-group lf-option-group--wide", "data-set-speed",
            speedIndex, _player.SpeedSteps, PlayerDefaults.SpeedLabel,
            index => ChangeSpeed(_player.SpeedSteps[index])));
        groups++;
        if (_player.QualityOptions.Count > 0)
        {
            panel.Children.Add(BuildOptionGroup(
                "清晰度", "lf-option-group", "data-set-quality",
                _player.QualityIndex.Value, _player.QualityOptions, static label => label, _player.SetQuality));
            groups++;
        }
        if (_player.AspectOptions.Count > 0)
        {
            panel.Children.Add(BuildOptionGroup(
                "画面", "lf-option-group", "data-set-aspect",
                _player.AspectIndex.Value, _player.AspectOptions, static label => label, _player.SetAspect));
            groups++;
        }
        if (groups == 1)
            panel.Style = "grid-template-columns: 1fr;";
        else if (groups == 2)
            panel.Style = "grid-template-columns: 1fr 1fr;";
        clip.Children.Add(panel);
        return tray;
    }
    private Div BuildTransport(DanmakuController? danmaku)
    {
        var left = new Div { Class = "lf-controls-left", Children = [BuildVolume()] };
        var transport = new Div { Class = "lf-transport", Role = Role.Group, AriaLabel = "播放控制" };
        transport.Children.Add(BuildTransportButton(
            "lf-button lf-button--episode has-tip", "prev", "上一集", "上一集",
            PlayerKitIcons.Prev, null, PrevEpisode, disabled: !_player.CanPrev));
        Button rewind = BuildTransportButton(
            "lf-button lf-button--skip has-tip", "rewind", "快退 10 秒", "快退 10 秒 · ←",
            PlayerKitIcons.Rewind, null, RewindPlayback, disabled: false);
        rewind.Children.Add(new Span("10") { Class = "lf-skip-glyph" });
        transport.Children.Add(rewind);
        transport.Children.Add(BuildPrimaryButton());
        Button forward = BuildTransportButton(
            "lf-button lf-button--skip has-tip", "forward", "快进 10 秒", "快进 10 秒 · →",
            PlayerKitIcons.Forward, null, ForwardPlayback, disabled: false);
        forward.Children.Add(new Span("10") { Class = "lf-skip-glyph" });
        transport.Children.Add(forward);
        transport.Children.Add(BuildTransportButton(
            "lf-button lf-button--episode has-tip", "next", "下一集", "下一集",
            PlayerKitIcons.Next, null, NextEpisode, disabled: !_player.CanNext));
        var right = new Div { Class = "lf-controls-right" };
        if (danmaku is not null)
        {
            var danmakuButton = BuildPill(
                "lf-pill lf-pill--danmaku", "danmakuBtn", "打开弹幕栏", "弹幕", OpenDanmakuBar,
                PlayerKitNodes.Icon(PlayerKitIcons.Danmaku, "lf-icon--16"),
                new Span("弹幕"));
            right.Children.Add(danmakuButton);
        }
        right.Children.Add(BuildPill(
            "lf-pill", "speedBtn", "切换播放倍速", "切换播放倍速", CycleSpeed,
            new Span(_player.SpeedLabel) { Class = "lf-pill__value" }));
        if (_player.QualityOptions.Count > 0)
        {
            right.Children.Add(BuildPill(
                "lf-pill", "qualityBtn", "切换清晰度", "切换清晰度", _player.CycleQuality,
                new Span(_player.QualityLabel) { Class = "lf-pill__value" }));
        }

        bool trayOpen = _player.IsTrayOpen.Value;
        var more = BuildPill(
            "lf-pill lf-pill--more", "moreBtn",
            trayOpen ? "收起更多播放设置" : "展开更多播放设置", "更多播放设置", ToggleTray,
            PlayerKitNodes.Icon(PlayerKitIcons.Sliders, "lf-icon--16"),
            new Span(trayOpen ? "收起" : "更多"),
            PlayerKitNodes.Icon(PlayerKitIcons.Chevron, "lf-icon--14 lf-pill__chev"));
        more.Ref = _moreButtonRef;
        more.Attributes["aria-expanded"] = trayOpen ? "true" : "false";
        more.Attributes["aria-controls"] = "tray";
        right.Children.Add(more);

        return new Div
        {
            Class = "lf-transport-row",
            Children = [left, transport, right],
        };
    }

    private Button BuildTransportButton(
        string className,
        string action,
        string ariaLabel,
        string tip,
        SvgDocument icon,
        string? iconClass,
        Action onClick,
        bool disabled)
    {
        var button = new Button
        {
            Class = className,
            Disabled = disabled,
            AriaLabel = ariaLabel,
            OnClick = _ => onClick(),
            Children = [PlayerKitNodes.Icon(icon, iconClass)],
        };
        button.Attributes["data-action"] = action;
        button.Attributes["data-tip"] = tip;
        return button;
    }

    private Button BuildPrimaryButton()
    {
        bool playing = _player.IsPlaying.Value;
        var button = new Button
        {
            Class = "lf-button lf-button--primary",
            AriaLabel = playing ? "暂停" : "播放",
            OnClick = _ => TogglePlayback(),
            Children =
            [
                PlayerKitNodes.Icon(PlayerKitIcons.Pause, "lf-icon--pause"),
                PlayerKitNodes.Icon(PlayerKitIcons.Play, "lf-icon--play"),
            ],
        };
        button.Attributes["data-action"] = "toggle";
        button.Attributes["data-tip"] = playing ? "暂停 · 空格" : "播放 · 空格";
        return button;
    }

    private static Button BuildPill(
        string className,
        string id,
        string ariaLabel,
        string title,
        Action onClick,
        params Node[] children)
    {
        var button = new Button
        {
            Id = id,
            Class = className,
            AriaLabel = ariaLabel,
            OnClick = _ => onClick(),
            Children = [.. children],
        };
        button.Attributes["title"] = title;
        return button;
    }

    private Div BuildVolume()
    {
        bool muted = _player.IsMuted.Value;

        var wrap = new Div { Id = "volumeWrap", Class = "lf-volume" };
        wrap.Attributes["data-muted"] = muted ? "true" : "false";

        var mute = new Button
        {
            Id = "volumeBtn",
            Class = "lf-button lf-button--ghost lf-volume-btn has-tip",
            AriaLabel = muted ? "取消静音" : "静音",
            OnClick = _ => ToggleMutePlayback(),
            Children =
            [
                PlayerKitNodes.Icon(PlayerKitIcons.Volume, "lf-icon--20 lf-icon--volume"),
                PlayerKitNodes.Icon(PlayerKitIcons.VolumeMuted, "lf-icon--20 lf-icon--muted"),
            ],
        };
        mute.Attributes["data-muted"] = muted ? "true" : "false";
        mute.Attributes["data-tip"] = muted ? "取消静音 · M" : "静音 · M";

        var slider = new Div
        {
            Id = "volumeRange",
            Class = "lf-slider lf-volume__slider",
            Ref = _volumeSliderRef,
            BindStyle = BuildVolumeStyle,
            TabIndex = 0,
            Role = Role.Slider,
            AriaLabel = "音量",
            OnPointerDown = OnVolumePointerDown,
            OnPointerMove = OnVolumePointerMove,
            OnPointerUp = OnVolumePointerUp,
            OnPointerCancel = OnVolumePointerUp,
            OnKeyDown = OnVolumeKeyDown,
            Children =
            [
                new Div
                {
                    Class = "lf-slider__rail",
                    Children =
                    [
                        new Div { Class = "lf-slider__fill" },
                        new Div { Class = "lf-slider__thumb" },
                    ],
                },
            ],
        };
        slider.Attributes["aria-valuemin"] = "0";
        slider.Attributes["aria-valuemax"] = "100";

        wrap.Children.Add(mute);
        wrap.Children.Add(slider);
        return wrap;
    }

    private string BuildVolumeStyle()
    {
        int percent = (int)Math.Round(_player.Volume.Value * 100);
        if (_volumeSliderRef.Current is { } target)
        {
            target.SetAttributeOverride("aria-valuenow", percent.ToString(CultureInfo.InvariantCulture));
            target.SetAttributeOverride("aria-valuetext", _player.Muted ? "已静音" : $"{percent}%");
        }
        return string.Create(CultureInfo.InvariantCulture, $"--fill: {percent}%;");
    }

    private void OnVolumePointerDown(PointerEvent e)
    {
        if (e.Button != PointerButtons.Left || !e.IsPrimary)
            return;
        _volumePointer = e.PointerId;
        e.CurrentTarget?.SetPointerCapture(e.PointerId);
        ChangeVolume(PointerRatio(e) * 100);
        e.PreventDefault();
    }

    private void OnVolumePointerMove(PointerEvent e)
    {
        if (_volumePointer == e.PointerId)
            ChangeVolume(PointerRatio(e) * 100);
    }

    private void OnVolumePointerUp(PointerEvent e)
    {
        if (_volumePointer != e.PointerId)
            return;
        _volumePointer = -1;
        if (e.CurrentTarget?.HasPointerCapture(e.PointerId) == true)
            e.CurrentTarget.ReleasePointerCapture(e.PointerId);
    }

    private void OnVolumeKeyDown(KeyEvent e)
    {
        double current = _player.Volume.Value * 100;
        double next;
        switch (e.Key)
        {
            case "ArrowLeft":
            case "ArrowDown":
                next = current - 5;
                break;
            case "ArrowRight":
            case "ArrowUp":
                next = current + 5;
                break;
            case "PageDown":
                next = current - 10;
                break;
            case "PageUp":
                next = current + 10;
                break;
            case "Home":
                next = 0;
                break;
            case "End":
                next = 100;
                break;
            default:
                return;
        }
        e.PreventDefault();
        e.StopPropagation();
        ChangeVolume(next);
    }
}
