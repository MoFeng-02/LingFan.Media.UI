using System.Diagnostics;
using LingFan.Media.Abstractions;

namespace LingFan.Media.UI.Shared;

/// <summary>
/// 把 <see cref="IMediaPlayer"/> 的音量与静音写入合并到后台串行执行，避免宿主在界面线程上逐事件同步写入。
/// </summary>
/// <remarks>
/// <para>部分音频输出（例如 WASAPI）的 Volume 设置会同步等待音频渲染线程；调用方只提交目标值即可继续运行。
/// 连续提交时只保留最新目标，首个目标立即开始，后续目标串行应用并与上一次应用至少间隔构造时指定的时间。</para>
/// <para>公共成员线程安全；<see cref="WriteFailed"/> 在后台线程触发。宿主在切换或解绑播放器时调用
/// <see cref="Bind"/>，尚未开始的旧播放器目标会被丢弃，已在执行中的写入会自然完成。</para>
/// </remarks>
public sealed class MediaVolumeWriter : IDisposable
{
    private const int DefaultMinimumIntervalMs = 40;
    private readonly object _gate = new();
    private readonly TimeSpan _minimumInterval;
    private IMediaPlayer? _boundPlayer;
    private IMediaPlayer? _applyingPlayer;
    private float _pendingVolume;
    private bool _pendingMuted;
    private bool _hasPending;
    private bool _pumpRunning;
    private bool _disposed;

    /// <summary>创建音量写入器。</summary>
    /// <param name="minimumInterval">相邻两次后台写入之间的最小间隔；为 <see langword="null"/> 时使用 40 毫秒，零表示不追加等待。</param>
    /// <exception cref="ArgumentOutOfRangeException">间隔为负。</exception>
    public MediaVolumeWriter(TimeSpan? minimumInterval = null)
    {
        TimeSpan interval = minimumInterval ?? TimeSpan.FromMilliseconds(DefaultMinimumIntervalMs);
        if (interval < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(minimumInterval), interval, "最小写入间隔不能为负。");
        _minimumInterval = interval;
    }

    /// <summary>后台写入播放器属性失败时触发；参数为失败时绑定的播放器与实际异常，在后台线程调用。</summary>
    public event Action<IMediaPlayer, Exception>? WriteFailed;

    /// <summary>当前绑定的播放器是否还有排队中或执行中的写入。</summary>
    public bool HasPendingWrites
    {
        get
        {
            lock (_gate)
            {
                if (_disposed)
                    return false;
                return (_hasPending && _boundPlayer is not null)
                    || (_applyingPlayer is not null && ReferenceEquals(_applyingPlayer, _boundPlayer));
            }
        }
    }

    /// <summary>绑定写入目标；切换目标或传入 <see langword="null"/> 会丢弃尚未开始的旧目标。</summary>
    /// <param name="player">目标播放器；为 <see langword="null"/> 时解绑。</param>
    /// <exception cref="ObjectDisposedException">写入器已经释放。</exception>
    public void Bind(IMediaPlayer? player)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (ReferenceEquals(_boundPlayer, player))
                return;
            _boundPlayer = player;
            _hasPending = false;
        }
    }

    /// <summary>提交音量与静音目标；未绑定时忽略，连续提交时只保留最新目标。</summary>
    /// <param name="volume">音量，按 0 到 1 夹取。</param>
    /// <param name="muted">是否静音。</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="volume"/> 不是有限值。</exception>
    /// <exception cref="ObjectDisposedException">写入器已经释放。</exception>
    public void Set(float volume, bool muted)
    {
        if (!float.IsFinite(volume))
            throw new ArgumentOutOfRangeException(nameof(volume), volume, "音量必须是有限值。");
        float clamped = Math.Clamp(volume, 0f, 1f);
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_boundPlayer is null)
                return;
            _pendingVolume = clamped;
            _pendingMuted = muted;
            _hasPending = true;
            if (_pumpRunning)
                return;
            _pumpRunning = true;
        }
        _ = Task.Run(PumpAsync);
    }

    /// <summary>解绑并丢弃尚未开始的目标；已经进入播放器属性 setter 的写入不会被中断。重复调用无副作用。</summary>
    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed)
                return;
            _disposed = true;
            _boundPlayer = null;
            _hasPending = false;
        }
    }

    private async Task PumpAsync()
    {
        try
        {
            while (true)
            {
                IMediaPlayer player;
                float volume;
                bool muted;
                lock (_gate)
                {
                    if (_disposed || !_hasPending || _boundPlayer is null)
                    {
                        _pumpRunning = false;
                        return;
                    }
                    player = _boundPlayer;
                    volume = _pendingVolume;
                    muted = _pendingMuted;
                    _hasPending = false;
                    _applyingPlayer = player;
                }

                Exception? error = null;
                try
                {
                    Apply(player, volume, muted);
                }
                catch (Exception ex)
                {
                    error = ex;
                }

                bool hasPending;
                bool reportError;
                lock (_gate)
                {
                    _applyingPlayer = null;
                    hasPending = !_disposed && _hasPending && _boundPlayer is not null;
                    reportError = error is not null && !_disposed && ReferenceEquals(_boundPlayer, player);
                    if (!hasPending)
                        _pumpRunning = false;
                }

                if (reportError)
                    RaiseWriteFailed(player, error!);
                if (!hasPending)
                    return;
                if (_minimumInterval > TimeSpan.Zero)
                    await Task.Delay(_minimumInterval).ConfigureAwait(false);
            }
        }
        catch (Exception ex)
        {
            lock (_gate)
            {
                _applyingPlayer = null;
                _pumpRunning = false;
                _hasPending = false;
            }
            Debug.WriteLine(ex);
        }
    }

    private static void Apply(IMediaPlayer player, float volume, bool muted)
    {
        bool volumeChanged = player.Volume != volume;
        bool muteChanged = player.IsMuted != muted;
        if (!muted)
        {
            if (volumeChanged)
                player.Volume = volume;
            if (muteChanged)
                player.IsMuted = false;
            return;
        }
        if (muteChanged)
            player.IsMuted = true;
        if (volumeChanged)
            player.Volume = volume;
    }

    private void RaiseWriteFailed(IMediaPlayer player, Exception error)
    {
        Action<IMediaPlayer, Exception>? handlers = WriteFailed;
        if (handlers is null)
            return;
        foreach (Action<IMediaPlayer, Exception> handler in handlers.GetInvocationList())
        {
            try
            {
                handler(player, error);
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex);
            }
        }
    }
}
