using AwAUI.Platform;
using AwAUI.Threading;
using AwAUI.UI;
using LingFan.Media.UI.Shared;

namespace LingFan.Media.UI.AwAUI;

public sealed partial class VideoViewPlayer
{
    private IMediaPlayer? _attachedPlayer;
    private IBufferManager? _attachedBuffer;
    private IDispatcher? _dispatcher;
    private readonly MediaVolumeWriter _volumeWriter = new();

    private void AttachPlayer(IMediaPlayer? next, UIRoot root)
    {
        _dispatcher = root.Host?.Dispatcher ?? _dispatcher;
        if (ReferenceEquals(_attachedPlayer, next))
        {
            if (next is not null)
                SyncPlayerState(next);
            return;
        }

        _volumeWriter.Bind(null);
        if (_attachedPlayer is { } previous)
        {
            previous.StateChanged -= OnPlayerStateChanged;
            previous.PositionChanged -= OnPlayerPositionChanged;
            previous.ErrorOccurred -= OnPlayerError;
        }

        _attachedPlayer = next;
        _volumeWriter.Bind(next);
        if (next is null)
            return;
        next.StateChanged += OnPlayerStateChanged;
        next.PositionChanged += OnPlayerPositionChanged;
        next.ErrorOccurred += OnPlayerError;
        SyncPlayerState(next);
    }

    private void AttachBuffer(IBufferManager? next, UIRoot root)
    {
        _dispatcher = root.Host?.Dispatcher ?? _dispatcher;
        if (ReferenceEquals(_attachedBuffer, next))
        {
            if (next is not null)
                _player.SetBufferedSeconds(next.BufferedDuration.TotalSeconds);
            return;
        }

        if (_attachedBuffer is { } previous)
            previous.BufferProgressChanged -= OnBufferProgressChanged;
        _attachedBuffer = next;
        if (next is null)
        {
            _player.SetBufferedSeconds(0);
            return;
        }
        next.BufferProgressChanged += OnBufferProgressChanged;
        _player.SetBufferedSeconds(next.BufferedDuration.TotalSeconds);
    }

    private void DetachMedia()
    {
        _volumeWriter.Bind(null);
        if (_attachedPlayer is { } player)
        {
            player.StateChanged -= OnPlayerStateChanged;
            player.PositionChanged -= OnPlayerPositionChanged;
            player.ErrorOccurred -= OnPlayerError;
            _attachedPlayer = null;
        }
        if (_attachedBuffer is { } buffer)
        {
            buffer.BufferProgressChanged -= OnBufferProgressChanged;
            _attachedBuffer = null;
        }
    }

    private void SyncPlayerState(IMediaPlayer player)
    {
        _player.SetDurationSeconds(player.Duration.TotalSeconds);
        _player.SetPositionSeconds(player.Position.TotalSeconds);
        _player.SetPlaybackState(player.State);
        if (!_volumeWriter.HasPendingWrites)
            _player.ApplyVolume(player.Volume, player.IsMuted);
        _player.ApplyPlaybackRate(player.PlaybackRate);
        OnPlaybackStateChanged();
    }

    private void OnPlayerStateChanged(object? sender, MediaStateChangedEventArgs e)
    {
        PostToUi(() =>
        {
            if (ReferenceEquals(sender, _attachedPlayer) && sender is IMediaPlayer player)
                SyncPlayerState(player);
        });
    }

    private void OnPlayerPositionChanged(object? sender, TimeSpan position)
    {
        PostToUi(() =>
        {
            if (!ReferenceEquals(sender, _attachedPlayer) || sender is not IMediaPlayer player)
                return;
            // 结束态固定在时长处；迟到的进度事件在界面线程采样播放器当前位置，不能回写事件携带的旧值。
            if (player.State == MediaState.Ended)
                return;
            _player.SetPositionSeconds(player.Position.TotalSeconds);
        });
    }

    private void OnPlayerError(object? sender, MediaErrorEventArgs e)
    {
        PostToUi(() =>
        {
            if (ReferenceEquals(sender, _attachedPlayer))
                _player.ShowToast(Localization.PlaybackError);
        });
    }

    private void OnBufferProgressChanged(object? sender, BufferProgressEventArgs e)
    {
        PostToUi(() =>
        {
            if (ReferenceEquals(sender, _attachedBuffer))
                _player.SetBufferedSeconds(e.BufferedDuration.TotalSeconds);
        });
    }

    private void PostToUi(Action action)
    {
        if (_dispatcher is { } dispatcher && !dispatcher.CheckAccess())
        {
            dispatcher.Post(action);
            return;
        }
        action();
    }

    private void RunCommand(Func<Task> command)
    {
        Task task;
        try
        {
            task = command();
        }
        catch (Exception ex)
        {
            ReportPlaybackError(ex);
            return;
        }
        if (task.IsCompletedSuccessfully)
            return;
        _ = task.ContinueWith(
            completed =>
            {
                Exception? error = completed.Exception;
                if (error is not null)
                    PostToUi(() => ReportPlaybackError(error));
            },
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
    }

    private void ReportPlaybackError(Exception error)
    {
        System.Diagnostics.Debug.WriteLine(error.GetBaseException().Message);
        _player.ShowToast(Localization.PlaybackActionFailed);
    }

    private void TogglePlayback()
    {
        if (_attachedPlayer is not { } player)
            return;
        if (player.State == MediaState.Playing)
            RunCommand(player.PauseAsync);
        else
            RunCommand(player.PlayAsync);
    }

    private void ResumePlayback()
    {
        if (_attachedPlayer is { } player)
            RunCommand(player.PlayAsync);
    }

    private void SeekToSeconds(double seconds)
    {
        if (_attachedPlayer is not { } player)
            return;
        double target = PlayerDefaults.Clamp(seconds, 0, _player.Duration.Value);
        _player.SetPositionSeconds(target);
        RunCommand(() => player.SeekAsync(TimeSpan.FromSeconds(target)));
    }

    private void SeekBy(double delta) => SeekToSeconds(_player.Position.Value + delta);

    private void RewindPlayback()
    {
        SeekBy(-PlayerDefaults.SkipSeconds);
        _player.ShowToast(Localization.Rewind);
    }

    private void ForwardPlayback()
    {
        SeekBy(PlayerDefaults.SkipSeconds);
        _player.ShowToast(Localization.Forward);
    }

    private void ChangeSpeed(double value)
    {
        if (!_player.SpeedSteps.Contains(value))
            return;
        if (_attachedPlayer is { } player)
        {
            try
            {
                player.PlaybackRate = (float)value;
            }
            catch (Exception ex)
            {
                ReportPlaybackError(ex);
                return;
            }
        }
        _player.SetSpeedValue(value);
    }

    private void CycleSpeed()
    {
        IReadOnlyList<double> steps = _player.SpeedSteps;
        if (steps.Count == 0)
            return;
        int index = 0;
        for (int i = 0; i < steps.Count; i++)
        {
            if (steps[i] == _player.Speed.Value)
                index = i;
        }
        ChangeSpeed(steps[(index + 1) % steps.Count]);
    }

    private void ChangeVolume(double percent)
    {
        double next = PlayerDefaults.Clamp(percent / PlayerDefaults.PercentScale, 0, 1);
        bool muted = next <= PlayerDefaults.MuteThreshold;
        _player.SetVolumeState(next, muted);
        _volumeWriter.Set((float)next, muted);
    }

    private void ToggleMutePlayback()
    {
        bool currentlyMuted = _player.Muted;
        if (currentlyMuted)
        {
            double restore = _player.Volume.Value <= PlayerDefaults.MuteThreshold
                ? _player.RestoreVolume
                : _player.Volume.Value;
            ChangeVolume(restore * PlayerDefaults.PercentScale);
            _player.ShowToast(Localization.VolumeToast(
                (int)Math.Round(restore * PlayerDefaults.PercentScale)));
            return;
        }
        _player.SetMuted(true);
        _volumeWriter.Set((float)_player.Volume.Value, muted: true);
        _player.ShowToast(Localization.Muted);
    }

    private void OnVolumeWriteFailed(IMediaPlayer player, Exception error)
    {
        PostToUi(() =>
        {
            if (!ReferenceEquals(_attachedPlayer, player))
                return;
            ReportPlaybackError(error);
            SyncPlayerState(player);
        });
    }
}
