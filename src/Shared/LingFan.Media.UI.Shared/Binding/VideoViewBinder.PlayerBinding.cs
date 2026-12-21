using Microsoft.Extensions.Logging;

namespace LingFan.Media.UI.Shared;

// VideoViewBinder 的播放器绑定职责段：SetPlayer 的订阅切换、加载状态映射与迟到事件归属校验、
// 帧订阅收敛、管线线程的 PresentFrame 投递与字幕转发。
public sealed partial class VideoViewBinder
{
    /// <summary>
    /// 绑定或解绑播放器（同一引用重复设置无副作用）：退订旧播放器的全部事件，订阅新播放器的
    /// <see cref="IMediaPlayer.StateChanged"/> 与 <see cref="IMediaPlayer.SubtitleReceived"/>，
    /// 按 <see cref="IMediaPlayer.Session"/> 是否为空同步通知初始加载状态，并收敛帧订阅。
    /// 解绑不改加载状态、不清字幕。
    /// </summary>
    /// <param name="player">要绑定的播放器；<see langword="null"/> 表示解绑。</param>
    public void SetPlayer(IMediaPlayer? player)
    {
        if (_disposed || ReferenceEquals(_player, player))
            return;

        if (_player is { } oldPlayer)
        {
            if (_videoSinkSubscribed)
            {
                oldPlayer.VideoFrameAvailable -= PresentFrame;
                _videoSinkSubscribed = false;
            }

            oldPlayer.StateChanged -= OnPlayerStateChanged;
            oldPlayer.SubtitleReceived -= OnSubtitleReceived;
            _player = null;
        }

        if (player is { } newPlayer)
        {
            _player = newPlayer;
            newPlayer.StateChanged += OnPlayerStateChanged;
            newPlayer.SubtitleReceived += OnSubtitleReceived;

            bool loading = newPlayer.Session is null;
            _isLoading = loading;
            _host.SetLoading(loading);

            RefreshFrameSubscription();
        }
    }

    /// <summary>
    /// 收敛 <see cref="IMediaPlayer.VideoFrameAvailable"/> 订阅：仅当播放器非空、渲染器非空且
    /// 宿主 <see cref="IVideoViewBinderHost.CanPresent"/> 为 <see langword="true"/> 时订阅，否则退订。幂等。
    /// </summary>
    public void RefreshFrameSubscription()
    {
        if (_disposed)
            return;

        bool shouldSubscribe = _player is not null
            && Volatile.Read(ref _renderer) is not null
            && _host.CanPresent;

        if (shouldSubscribe && !_videoSinkSubscribed)
        {
            _player!.VideoFrameAvailable += PresentFrame;
            _videoSinkSubscribed = true;
        }
        else if (!shouldSubscribe && _videoSinkSubscribed)
        {
            _player?.VideoFrameAvailable -= PresentFrame;
            _videoSinkSubscribed = false;
        }
    }

    /// <summary>
    /// 管线线程的帧投递入口：把帧只读借给当前渲染器，成功后通知宿主。
    /// 渲染器为空时无操作；渲染器抛 <see cref="ObjectDisposedException"/> 视为拆除竞态并静默丢弃；
    /// 其它异常记日志后丢弃本帧。绝不释放帧，也不向调用方抛异常。
    /// </summary>
    /// <param name="frame">只读借用的视频帧（所有权归管线）。</param>
    public void PresentFrame(VideoFrame frame)
    {
        IVideoRenderer? renderer = Volatile.Read(ref _renderer);
        if (renderer is null)
            return;

        try
        {
            renderer.Present(frame);
        }
        catch (ObjectDisposedException)
        {
            // 渲染器正在被 UI 线程拆除：本帧丢弃即可，不是错误。
            return;
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "渲染器 Present 抛出异常（本帧丢弃，渲染器可能已失效）。");
            return;
        }

        try
        {
            _host.OnFramePresented(renderer, frame);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "宿主 OnFramePresented 回调抛出异常（已忽略，后续帧不受影响）。");
        }
    }

    /// <summary>
    /// 播放器状态变化（可能在任意线程）：投递到 UI 线程后按当前绑定复判，
    /// 仅 <see cref="MediaState.Opening"/> 与 <see cref="MediaState.Buffering"/> 为加载中。
    /// </summary>
    private void OnPlayerStateChanged(object? sender, MediaStateChangedEventArgs e)
    {
        IMediaPlayer? source = sender as IMediaPlayer ?? _player;
        if (source is null)
            return;

        bool loading = e.NewState is MediaState.Opening or MediaState.Buffering;
        _host.Post(() =>
        {
            if (_disposed || _player is null || !ReferenceEquals(_player, source))
                return;

            _isLoading = loading;
            _host.SetLoading(loading);
        });
    }

    /// <summary>字幕帧到达（与播放器事件同线程）：转发给宿主；解绑或释放后的迟到事件忽略。</summary>
    private void OnSubtitleReceived(object? sender, SubtitleFrame? subtitle)
    {
        if (_disposed)
            return;
        if (sender is IMediaPlayer source && !ReferenceEquals(_player, source))
            return;

        try
        {
            _host.OnSubtitleReceived(subtitle);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "宿主 OnSubtitleReceived 回调抛出异常（已忽略）。");
        }
    }
}
