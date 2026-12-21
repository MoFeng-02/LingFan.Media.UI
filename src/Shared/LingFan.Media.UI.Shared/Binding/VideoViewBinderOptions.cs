namespace LingFan.Media.UI.Shared;

/// <summary>渲染器工厂的候选顺序。</summary>
public enum RendererResolutionOrder
{
    /// <summary>按 DI 注册顺序尝试（Avalonia、MAUI 的既有语义）。</summary>
    RegistrationOrder,

    /// <summary>按 DI 注册的逆序尝试，后注册优先（AwAUI 的既有语义）。</summary>
    ReverseRegistrationOrder,
}

/// <summary>
/// <see cref="VideoViewBinder"/> 的构造选项；只在构造时读取。
/// </summary>
public sealed class VideoViewBinderOptions
{
    /// <summary>候选工厂的尝试顺序。默认 <see cref="RendererResolutionOrder.RegistrationOrder"/>。</summary>
    public RendererResolutionOrder ResolutionOrder { get; init; } = RendererResolutionOrder.RegistrationOrder;

    /// <summary>
    /// 渲染器资格判定；返回 <see langword="false"/> 的候选不 Attach、不 Dispose、不拉黑（实例可能归工厂所有）。
    /// 为 <see langword="null"/> 时所有候选都视为适用。
    /// </summary>
    public Func<IVideoRenderer, bool>? RendererFilter { get; init; }

    /// <summary>
    /// 标记 DI 列表里与兜底等价的工厂：先从候选中剔除，再由 <see cref="FallbackFactory"/> 统一追加到末位。
    /// 为 <see langword="null"/> 时不移除任何 DI 工厂。
    /// </summary>
    public Func<IVideoRendererFactory, bool>? IsFallbackFactory { get; init; }

    /// <summary>恒追加到候选末位的兜底工厂；为 <see langword="null"/> 时没有兜底候选。</summary>
    public Func<IVideoRendererFactory>? FallbackFactory { get; init; }

    /// <summary>
    /// 是否订阅实现了 <see cref="IRendererHealth"/> 的渲染器的 <see cref="IRendererHealth.Unhealthy"/> 事件。
    /// 默认 <see langword="true"/>。
    /// </summary>
    public bool TrackHealth { get; init; } = true;
}
