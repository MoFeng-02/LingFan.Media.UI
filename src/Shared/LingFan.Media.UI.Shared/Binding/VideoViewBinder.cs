using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace LingFan.Media.UI.Shared;

/// <summary>
/// 把 <see cref="IMediaPlayer"/> 与 <see cref="IVideoRenderer"/> 的绑定编排收敛为宿主无关的一份实现：
/// 播放器事件订阅、加载状态映射、渲染器回退链、健康拉黑与帧投递。
/// </summary>
/// <remarks>
/// <para><b>线程模型</b>：构造函数、<see cref="SetServices"/>、<see cref="SetPreferredRenderer"/>、<see cref="SetPlayer"/>、
/// <see cref="EnsureRenderer"/>、<see cref="RebuildRenderer"/>、<see cref="DetachRenderer"/>、
/// <see cref="RefreshFrameSubscription"/> 与 <see cref="Dispose"/> 只允许在 UI 线程调用；
/// <see cref="PresentFrame"/> 在管线线程调用，只读取 <see cref="Renderer"/> 的原子快照，不触碰订阅状态。</para>
/// <para><b>不持有</b>：任何 UI 框架类型、控件属性、表面/句柄、GPU 资源与 <see cref="AspectRatioMode"/> 应用逻辑；
/// 这些由宿主的 <see cref="IVideoViewBinderHost"/> 实现或控件自身完成。</para>
/// <para><b>帧所有权</b>：协调器只把帧只读借给渲染器，绝不释放帧。</para>
/// </remarks>
public sealed partial class VideoViewBinder : IDisposable
{
    private readonly IVideoViewBinderHost _host;
    private readonly VideoViewBinderOptions _options;
    private readonly HashSet<Type> _failedFactories = new();
    private ILogger? _logger;
    private IServiceProvider? _services;
    private Type? _preferredRendererType;
    private IMediaPlayer? _player;
    private IVideoRenderer? _renderer;
    private Type? _activeFactoryType;
    private Action? _healthHandler;
    private bool _videoSinkSubscribed;
    private bool _isLoading;
    private bool _disposed;

    /// <summary>创建绑定协调器；构造后不自动绑定播放器，也不自动建立渲染器。</summary>
    /// <param name="host">控件提供的钩子集合。</param>
    /// <param name="options">候选顺序、过滤、兜底与健康跟踪选项；为 <see langword="null"/> 时使用默认值。</param>
    /// <param name="logger">可选日志器；为 <see langword="null"/> 时在 <see cref="SetServices"/> 时尝试从服务容器解析。</param>
    /// <param name="services">可选服务容器，用于解析 <see cref="IVideoRendererFactory"/> 注册。</param>
    /// <exception cref="ArgumentNullException"><paramref name="host"/> 为 <see langword="null"/>。</exception>
    public VideoViewBinder(
        IVideoViewBinderHost host,
        VideoViewBinderOptions? options = null,
        ILogger? logger = null,
        IServiceProvider? services = null)
    {
        ArgumentNullException.ThrowIfNull(host);
        _host = host;
        _options = options ?? new VideoViewBinderOptions();
        _logger = logger;
        _services = services;
    }

    /// <summary>当前绑定的播放器；未绑定时为 <see langword="null"/>。仅 UI 线程读取。</summary>
    public IMediaPlayer? Player => _player;

    /// <summary>当前附加的渲染器；未建立或已拆除时为 <see langword="null"/>。可在任意线程读取（原子快照）。</summary>
    public IVideoRenderer? Renderer => Volatile.Read(ref _renderer);

    /// <summary>当前生效的渲染器工厂类型；未建立或已拆除时为 <see langword="null"/>。诊断用，可在任意线程读取。</summary>
    public Type? ActiveFactoryType => Volatile.Read(ref _activeFactoryType);

    /// <summary>最近一次经 <see cref="IVideoViewBinderHost.SetLoading"/> 通知的加载状态。仅 UI 线程读取。</summary>
    public bool IsLoading => _isLoading;

    /// <summary>设置服务容器；只记录，不自动建立渲染器链。</summary>
    /// <param name="services">服务容器；为 <see langword="null"/> 时只使用 <see cref="VideoViewBinderOptions.FallbackFactory"/> 候选。</param>
    public void SetServices(IServiceProvider? services)
    {
        if (_disposed)
            return;

        _services = services;
        _logger ??= services?.GetService<ILogger<VideoViewBinder>>();
    }

    /// <summary>设置偏好渲染器类型；若当前已有渲染器，先拆除再按新偏好重建。</summary>
    /// <param name="rendererType">偏好类型（按工厂类型名包含其名称匹配）；<see langword="null"/> 表示不指定偏好。</param>
    public void SetPreferredRenderer(Type? rendererType)
    {
        if (_disposed)
            return;

        _preferredRendererType = rendererType;
        if (Volatile.Read(ref _renderer) is not null)
        {
            DetachRenderer();
            EnsureRenderer();
        }
    }

    /// <summary>拆除当前渲染器并尝试按当前偏好重新建立；当前无渲染器时只尝试建立。</summary>
    public void RebuildRenderer()
    {
        if (_disposed)
            return;

        DetachRenderer();
        EnsureRenderer();
    }

    /// <summary>解绑播放器、拆除当前渲染器并标记已释放；重复调用无副作用。</summary>
    public void Dispose()
    {
        if (_disposed)
            return;

        SetPlayer(null);
        DetachRenderer();
        _disposed = true;
    }
}
