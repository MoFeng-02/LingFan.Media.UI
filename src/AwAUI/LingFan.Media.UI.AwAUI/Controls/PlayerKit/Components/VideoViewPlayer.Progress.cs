using System.Globalization;
using AwAUI.Platform;
using AwAUI.UI;

namespace LingFan.Media.UI.AwAUI;

public sealed partial class VideoViewPlayer
{
    private int _lastAriaSecond = -1;
    private string? _lastAriaText;

    private Div BuildProgress()
    {
        PlayerController player = _player;
        double duration = player.Duration.Value;
        var root = new Div
        {
            Id = "scrub",
            Class = "lf-scrub",
            Ref = _scrubRef,
            BindClass = () => _dragRatio.Value is null ? "lf-scrub" : "lf-scrub is-dragging",
            BindStyle = BuildScrubStyle,
            TabIndex = 0,
            Role = Role.Slider,
            AriaLabel = Localization.PlaybackProgress,
            OnPointerDown = OnScrubPointerDown,
            OnPointerMove = OnScrubPointerMove,
            OnPointerUp = OnScrubPointerUp,
            OnPointerCancel = OnScrubPointerUp,
            OnPointerLeave = OnScrubPointerLeave,
            OnKeyDown = OnScrubKeyDown,
        };
        root.Attributes["aria-valuemin"] = "0";
        root.Attributes["aria-valuemax"] = PlayerKitNodes.Invariant(duration);

        var track = new Div { Class = "lf-scrub__track" };
        track.Children.Add(new Span { Class = "lf-scrub__buffer" });
        track.Children.Add(new Span { Class = "lf-scrub__fill" });
        for (int index = 1; index < player.Chapters.Count; index++)
        {
            PlayerChapter chapter = player.Chapters[index];
            track.Children.Add(new Span
            {
                Key = index,
                Class = "lf-scrub__chapter",
                Style = string.Create(
                    CultureInfo.InvariantCulture, $"--at: {chapter.At * PlayerDefaults.PercentScale:0.0}%;"),
            });
        }
        track.Children.Add(new Span { Class = "lf-scrub__thumb" });
        root.Children.Add(track);

        var tipTime = new Text { BindContent = () => PlayerDefaults.FormatTime(TipTime()) };
        var tip = new Div { Id = "scrubTip", Class = "lf-scrub__tip", Children = [tipTime] };
        if (player.Chapters.Count > 0)
        {
            tip.Children.Add(new Span(" "));
            tip.Children.Add(new Text { Class = "lf-scrub__tip-chapter", BindContent = () => TipChapter().Title });
        }
        tip.Attributes["role"] = "presentation";
        root.Children.Add(tip);
        return root;
    }

    private string BuildScrubStyle()
    {
        PlayerController player = _player;
        double progress = player.ProgressRatio;
        double? drag = _dragRatio.Value;
        double? hover = _hoverRatio.Value;
        double display = drag ?? hover ?? progress;
        double shown = drag ?? progress;
        double time = player.Position.Value;
        string value = string.Create(
            CultureInfo.InvariantCulture,
            $"--p: {shown * PlayerDefaults.PercentScale:0.000}%; --buffer: {player.BufferRatio * PlayerDefaults.PercentScale:0.000}%; --tip-x: {Math.Clamp(display, 0, 1) * PlayerDefaults.PercentScale:0.00}%;");

        Element? target = _scrubRef.Current;
        int second = (int)Math.Floor(time);
        string chapter = player.Chapter.Label;
        string ariaText = chapter.Length == 0
            ? PlayerDefaults.FormatTime(time)
            : $"{PlayerDefaults.FormatTime(time)}，{chapter}";
        if (target is not null && (second != _lastAriaSecond || !string.Equals(ariaText, _lastAriaText, StringComparison.Ordinal)))
        {
            _lastAriaSecond = second;
            _lastAriaText = ariaText;
            target.SetAttributeOverride("aria-valuenow", ((int)Math.Floor(time)).ToString(CultureInfo.InvariantCulture));
            target.SetAttributeOverride("aria-valuetext", ariaText);
        }
        return value;
    }

    private double TipTime()
    {
        double duration = _player.Duration.Value;
        if (_dragRatio.Value is { } drag)
            return drag * duration;
        if (_hoverRatio.Value is { } hover)
            return hover * duration;
        return _player.Position.Value;
    }

    private PlayerChapterInfo TipChapter() =>
        PlayerDefaults.ChapterAt(_player.Chapters, TipTime(), _player.Duration.Value, Localization);

    private void OnScrubPointerDown(PointerEvent e)
    {
        if (e.Button != PointerButtons.Left || !e.IsPrimary)
            return;
        double ratio = PointerRatio(e);
        _activeScrubPointer = e.PointerId;
        e.CurrentTarget?.SetPointerCapture(e.PointerId);
        _dragRatio.Value = ratio;
        e.PreventDefault();
    }

    private void OnScrubPointerMove(PointerEvent e)
    {
        double ratio = PointerRatio(e);
        if (_activeScrubPointer == e.PointerId)
        {
            _dragRatio.Value = ratio;
            return;
        }
        if (e.PointerType == PointerType.Mouse)
            _hoverRatio.Value = ratio;
    }

    private void OnScrubPointerUp(PointerEvent e)
    {
        if (_activeScrubPointer != e.PointerId)
            return;
        _activeScrubPointer = PlayerDefaults.NoPointerId;
        if (e.CurrentTarget?.HasPointerCapture(e.PointerId) == true)
            e.CurrentTarget.ReleasePointerCapture(e.PointerId);
        double ratio = _dragRatio.Value ?? PointerRatio(e);
        _dragRatio.Value = null;
        _hoverRatio.Value = null;
        SeekToSeconds(ratio * _player.Duration.Value);
    }

    private void OnScrubPointerLeave(PointerEvent e)
    {
        if (_activeScrubPointer < 0)
            _hoverRatio.Value = null;
    }

    private void OnScrubKeyDown(KeyEvent e)
    {
        double? absolute = null;
        double delta = 0;
        switch (e.Key)
        {
            case "ArrowLeft":
            case "ArrowDown":
                delta = -PlayerDefaults.ScrubKeyStepSeconds;
                break;
            case "ArrowRight":
            case "ArrowUp":
                delta = PlayerDefaults.ScrubKeyStepSeconds;
                break;
            case "PageDown":
                delta = -PlayerDefaults.ScrubPageStepSeconds;
                break;
            case "PageUp":
                delta = PlayerDefaults.ScrubPageStepSeconds;
                break;
            case "Home":
                absolute = 0;
                break;
            case "End":
                absolute = _player.Duration.Value;
                break;
            default:
                return;
        }
        e.PreventDefault();
        e.StopPropagation();
        if (absolute is { } target)
            SeekToSeconds(target);
        else
            SeekBy(delta);
    }

    private double PointerRatio(PointerEvent e)
    {
        Element? target = e.CurrentTarget;
        if (target is null)
            return 0;
        Rect rect = target.GetBoundingRect();
        if (rect.Width <= 0)
            return 0;
        return Math.Clamp((e.Position.X - rect.X) / rect.Width, 0, 1);
    }
}
