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
            Localization.Speed, "lf-option-group lf-option-group--wide", "data-set-speed",
            speedIndex, _player.SpeedSteps, PlayerDefaults.SpeedLabel,
            index => ChangeSpeed(_player.SpeedSteps[index])));
        groups++;
        if (_player.QualityOptions.Count > 0)
        {
            panel.Children.Add(BuildOptionGroup(
                Localization.Quality, "lf-option-group", "data-set-quality",
                _player.QualityIndex.Value, _player.QualityOptions, static label => label, _player.SetQuality));
            groups++;
        }
        if (_player.AspectOptions.Count > 0)
        {
            panel.Children.Add(BuildOptionGroup(
                Localization.Aspect, "lf-option-group", "data-set-aspect",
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
        var transport = new Div { Class = "lf-transport", Role = Role.Group, AriaLabel = Localization.PlaybackControls };
        transport.Children.Add(BuildTransportButton(
            "lf-button lf-button--episode has-tip", "prev", Localization.PreviousEpisode, Localization.PreviousEpisode,
            PlayerKitIcons.Prev, null, PrevEpisode, disabled: !_player.CanPrev));
        Button rewind = BuildTransportButton(
            "lf-button lf-button--skip has-tip", "rewind", Localization.Rewind, Localization.RewindHint,
            PlayerKitIcons.Rewind, null, RewindPlayback, disabled: false);
        rewind.Children.Add(new Span(PlayerDefaults.SkipGlyph) { Class = "lf-skip-glyph" });
        transport.Children.Add(rewind);
        transport.Children.Add(BuildPrimaryButton());
        Button forward = BuildTransportButton(
            "lf-button lf-button--skip has-tip", "forward", Localization.Forward, Localization.ForwardHint,
            PlayerKitIcons.Forward, null, ForwardPlayback, disabled: false);
        forward.Children.Add(new Span(PlayerDefaults.SkipGlyph) { Class = "lf-skip-glyph" });
        transport.Children.Add(forward);
        transport.Children.Add(BuildTransportButton(
            "lf-button lf-button--episode has-tip", "next", Localization.NextEpisode, Localization.NextEpisode,
            PlayerKitIcons.Next, null, NextEpisode, disabled: !_player.CanNext));
        var right = new Div { Class = "lf-controls-right" };
        if (danmaku is not null)
        {
            var danmakuButton = BuildPill(
                "lf-pill lf-pill--danmaku", "danmakuBtn", Localization.OpenDanmakuBar, Localization.Danmaku, OpenDanmakuBar,
                PlayerKitNodes.Icon(PlayerKitIcons.Danmaku, "lf-icon--16"),
                new Span(Localization.Danmaku));
            right.Children.Add(danmakuButton);
        }
        right.Children.Add(BuildPill(
            "lf-pill", "speedBtn", Localization.ToggleSpeed, Localization.ToggleSpeed, CycleSpeed,
            new Span(_player.SpeedLabel) { Class = "lf-pill__value" }));
        if (_player.QualityOptions.Count > 0)
        {
            right.Children.Add(BuildPill(
                "lf-pill", "qualityBtn", Localization.ToggleQuality, Localization.ToggleQuality, _player.CycleQuality,
                new Span(_player.QualityLabel) { Class = "lf-pill__value" }));
        }

        bool trayOpen = _player.IsTrayOpen.Value;
        var more = BuildPill(
            "lf-pill lf-pill--more", "moreBtn",
            trayOpen ? Localization.CollapseMoreSettings : Localization.ExpandMoreSettings,
            Localization.MoreSettings, ToggleTray,
            PlayerKitNodes.Icon(PlayerKitIcons.Sliders, "lf-icon--16"),
            new Span(trayOpen ? Localization.Collapse : Localization.More),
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
            AriaLabel = playing ? Localization.Pause : Localization.Play,
            OnClick = _ => TogglePlayback(),
            Children =
            [
                PlayerKitNodes.Icon(PlayerKitIcons.Pause, "lf-icon--pause"),
                PlayerKitNodes.Icon(PlayerKitIcons.Play, "lf-icon--play"),
            ],
        };
        button.Attributes["data-action"] = "toggle";
        button.Attributes["data-tip"] = playing ? Localization.PauseHint : Localization.PlayHint;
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
            AriaLabel = muted ? Localization.Unmute : Localization.Mute,
            OnClick = _ => ToggleMutePlayback(),
            Children =
            [
                PlayerKitNodes.Icon(PlayerKitIcons.Volume, "lf-icon--20 lf-icon--volume"),
                PlayerKitNodes.Icon(PlayerKitIcons.VolumeMuted, "lf-icon--20 lf-icon--muted"),
            ],
        };
        mute.Attributes["data-muted"] = muted ? "true" : "false";
        mute.Attributes["data-tip"] = muted ? Localization.UnmuteHint : Localization.MuteHint;

        var slider = new Div
        {
            Id = "volumeRange",
            Class = "lf-slider lf-volume__slider",
            Ref = _volumeSliderRef,
            BindStyle = BuildVolumeStyle,
            TabIndex = 0,
            Role = Role.Slider,
            AriaLabel = Localization.Volume,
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
        int percent = (int)Math.Round(_player.Volume.Value * PlayerDefaults.PercentScale);
        if (_volumeSliderRef.Current is { } target)
        {
            target.SetAttributeOverride("aria-valuenow", percent.ToString(CultureInfo.InvariantCulture));
            target.SetAttributeOverride("aria-valuetext", _player.Muted ? Localization.Muted : $"{percent}%");
        }
        return string.Create(CultureInfo.InvariantCulture, $"--fill: {percent}%;");
    }

    private void OnVolumePointerDown(PointerEvent e)
    {
        if (e.Button != PointerButtons.Left || !e.IsPrimary)
            return;
        _volumePointer = e.PointerId;
        e.CurrentTarget?.SetPointerCapture(e.PointerId);
        ChangeVolume(PointerRatio(e) * PlayerDefaults.PercentScale);
        e.PreventDefault();
    }

    private void OnVolumePointerMove(PointerEvent e)
    {
        if (_volumePointer == e.PointerId)
            ChangeVolume(PointerRatio(e) * PlayerDefaults.PercentScale);
    }

    private void OnVolumePointerUp(PointerEvent e)
    {
        if (_volumePointer != e.PointerId)
            return;
        _volumePointer = PlayerDefaults.NoPointerId;
        if (e.CurrentTarget?.HasPointerCapture(e.PointerId) == true)
            e.CurrentTarget.ReleasePointerCapture(e.PointerId);
    }

    private void OnVolumeKeyDown(KeyEvent e)
    {
        double current = _player.Volume.Value * PlayerDefaults.PercentScale;
        double next;
        switch (e.Key)
        {
            case "ArrowLeft":
            case "ArrowDown":
                next = current - PlayerDefaults.VolumeKeyStep;
                break;
            case "ArrowRight":
            case "ArrowUp":
                next = current + PlayerDefaults.VolumeKeyStep;
                break;
            case "PageDown":
                next = current - PlayerDefaults.VolumePageStep;
                break;
            case "PageUp":
                next = current + PlayerDefaults.VolumePageStep;
                break;
            case "Home":
                next = 0;
                break;
            case "End":
                next = PlayerDefaults.PercentScale;
                break;
            default:
                return;
        }
        e.PreventDefault();
        e.StopPropagation();
        ChangeVolume(next);
    }
}
