using LingFan.Media.Abstractions;

namespace LingFan.Media.UI.Shared.Tests;

// 假工厂：每个具体类型名不同（用于顺序、偏好 Contains 匹配与按类型拉黑），可配置 Create 异常与渲染器属性。
internal class FakeFactory : IVideoRendererFactory
{
    private readonly BindingTestLog _log;

    public FakeFactory(BindingTestLog log) => _log = log;

    public int CreateCount { get; private set; }

    public List<FakeRenderer> Created { get; } = new();

    public Exception? CreateException { get; set; }

    public Action<FakeRenderer>? ConfigureRenderer { get; set; }

    public FakeRenderer LastCreated => Created[^1];

    public virtual IVideoRenderer Create()
    {
        CreateCount++;
        _log.Add($"{GetType().Name}:Create");
        if (CreateException is not null)
            throw CreateException;

        string label = GetType().Name.EndsWith("Factory", StringComparison.Ordinal)
            ? GetType().Name[..^"Factory".Length]
            : GetType().Name;
        var renderer = new FakeRenderer(label, _log);
        ConfigureRenderer?.Invoke(renderer);
        Created.Add(renderer);
        return renderer;
    }
}

internal sealed class AlphaFactory : FakeFactory
{
    public AlphaFactory(BindingTestLog log) : base(log) { }
}

internal sealed class BetaFactory : FakeFactory
{
    public BetaFactory(BindingTestLog log) : base(log) { }
}

internal sealed class GammaFactory : FakeFactory
{
    public GammaFactory(BindingTestLog log) : base(log) { }
}

internal sealed class FallbackFactory : FakeFactory
{
    public FallbackFactory(BindingTestLog log) : base(log) { }
}

// 偏好匹配用的类型名（与工厂类型名 Contains 约定对应：AlphaFactory 包含 Alpha，FallbackFactory 包含 Fallback）。
internal sealed class Alpha
{
}

internal sealed class Beta
{
}

internal sealed class Gamma
{
}

internal sealed class Fallback
{
}

// 假服务容器：只响应 IEnumerable<IVideoRendererFactory> 解析；可配置抛异常以验证解析失败的容错。
internal sealed class FakeServices : IServiceProvider
{
    private readonly List<IVideoRendererFactory> _factories;

    public FakeServices(params IVideoRendererFactory[] factories) => _factories = factories.ToList();

    public Exception? ThrowOnGet { get; set; }

    public object? GetService(Type serviceType)
    {
        if (ThrowOnGet is not null)
            throw ThrowOnGet;
        if (serviceType == typeof(IEnumerable<IVideoRendererFactory>))
            return _factories;
        return null;
    }
}
