using AwAUI.Platform;
using AwAUI.UI;

namespace LingFan.Media.UI.AwAUI;

public sealed partial class VideoViewPlayer
{
    private readonly State<bool> _chromeHidden = new(false);
    private readonly State<bool> _touchUi = new(false);
    private UIClock? _chromeClock;
    private IDisposable? _hideTimer;
    private TimeSpan _lastActivityAt;

    private TimeSpan IdleDelay => AutoHideDelay ?? (_touchUi.Peek() ? PlayerDefaults.TouchAutoHideDelay : PlayerDefaults.DesktopAutoHideDelay);

    private void AttachChrome(UIRoot root)
    {
        _chromeClock = root.Clock;
        _touchUi.Value = root.HasCoarsePrimaryPointer;
        _chromeHidden.Value = false;
        _lastActivityAt = root.Clock?.Now ?? TimeSpan.Zero;
    }

    private void DetachChrome()
    {
        CancelHideTimer();
        _chromeClock = null;
    }

    private string BuildPlayerClass()
    {
        bool hidden = _chromeHidden.Value;
        bool touch = _touchUi.Value;
        bool keep = KeepDanmakuWhenIdle;
        if (!hidden && !touch && !keep)
            return "lf-player";
        string result = "lf-player";
        if (hidden)
            result += " is-chrome-hidden";
        if (touch)
            result += " is-touch";
        if (keep)
            result += " keep-danmaku";
        return result;
    }

    private void OnPointerMoveActivity(PointerEvent e)
    {
        if (!_touchUi.Peek())
            OnUserActivity();
    }

    private void OnPointerEnterActivity(PointerEvent e)
    {
        if (!_touchUi.Peek())
            OnUserActivity();
    }

    private void OnPointerDownActivity(PointerEvent e)
    {
        if (!_chromeHidden.Peek())
            OnUserActivity();
    }

    private void OnWheelActivity(WheelEvent e) => OnUserActivity();

    private void OnRootClickActivity(PointerEvent e) => OnUserActivity();

    private void OnUserActivity()
    {
        if (_chromeClock is not { } clock)
            return;
        _lastActivityAt = clock.Now;
        if (_chromeHidden.Peek())
            _chromeHidden.Value = false;
        if (CanAutoHide())
            EnsureHideTimer();
        else
            CancelHideTimer();
    }

    private bool CanAutoHide()
    {
        if (!AutoHideChrome || !_player.IsPlaying.Peek() || !_player.HasEpisodes)
            return false;
        if (_danmakuBarOpen.Peek() || _player.IsTrayOpen.Peek())
            return false;
        if (Danmaku is { } danmaku && danmaku.SettingsOpen.Peek())
            return false;
        if (Root is { } root &&
            root.FocusManager.FocusedElement is { IsAttached: true } focused &&
            PlayerKitNodes.IsEditableTarget(focused))
            return false;
        return true;
    }

    private void EnsureHideTimer()
    {
        if (_hideTimer is not null || _chromeClock is not { } clock)
            return;
        TimeSpan remaining = IdleDelay - (clock.Now - _lastActivityAt);
        if (remaining < TimeSpan.Zero)
            remaining = TimeSpan.Zero;
        _hideTimer = clock.Schedule(remaining, OnIdleTimer);
    }

    private void OnIdleTimer()
    {
        _hideTimer = null;
        if (_chromeClock is not { } clock || !CanAutoHide())
            return;
        TimeSpan elapsed = clock.Now - _lastActivityAt;
        if (elapsed < IdleDelay)
        {
            _hideTimer = clock.Schedule(IdleDelay - elapsed, OnIdleTimer);
            return;
        }
        _chromeHidden.Value = true;
    }

    private void CancelHideTimer()
    {
        _hideTimer?.Dispose();
        _hideTimer = null;
    }

    private void OnPlaybackStateChanged()
    {
        if (_chromeClock is not { } clock)
            return;
        if (!CanAutoHide())
        {
            _chromeHidden.Value = false;
            CancelHideTimer();
            return;
        }
        _lastActivityAt = clock.Now;
        if (_chromeHidden.Peek())
            _chromeHidden.Value = false;
        EnsureHideTimer();
    }

    private void OnChromeOptionsChanged()
    {
        if (!AutoHideChrome)
        {
            _chromeHidden.Value = false;
            CancelHideTimer();
            return;
        }
        if (_chromeHidden.Peek() && !CanAutoHide())
            _chromeHidden.Value = false;
        CancelHideTimer();
        if (CanAutoHide())
        {
            if (_chromeClock is { } clock)
                _lastActivityAt = clock.Now;
            EnsureHideTimer();
        }
    }

    private void HideChromeNow()
    {
        if (!CanAutoHide())
            return;
        CancelHideTimer();
        _chromeHidden.Value = true;
    }
}
