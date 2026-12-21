using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace LingFan.Media.UI.Shared;

// VideoViewBinder 的渲染器链职责段：候选解析与排序、过滤与兜底、Create + Attach 回退、
// 健康事件订阅与不健康拉黑重建、固定顺序拆除。
public sealed partial class VideoViewBinder
{
    /// <summary>
    /// 按选项建立渲染器链：解析 DI 工厂、按注册顺序排序、过滤、偏好置顶、追加兜底，
    /// 逐个 <c>Create()</c> + <c>Attach()</c>，失败的候选 best-effort 清理后回退到下一个。
    /// </summary>
    /// <returns>
    /// 成功附加并发布渲染器返回 <see langword="true"/>；已有渲染器、已释放或全部候选失败返回 <see langword="false"/>。
    /// </returns>
    public bool EnsureRenderer()
    {
        if (_disposed || Volatile.Read(ref _renderer) is not null)
            return false;

        List<IVideoRendererFactory> candidates = new();
        if (_services is not null)
        {
            try
            {
                candidates.AddRange(_services.GetServices<IVideoRendererFactory>());
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "解析 IVideoRendererFactory 失败，候选视为空。");
            }
        }

        if (_options.ResolutionOrder == RendererResolutionOrder.ReverseRegistrationOrder)
            candidates.Reverse();

        if (_options.IsFallbackFactory is { } isFallback)
            candidates.RemoveAll(factory => isFallback(factory));

        if (_preferredRendererType is { } preferred)
        {
            for (int i = 0; i < candidates.Count; i++)
            {
                if (candidates[i].GetType().Name.Contains(preferred.Name, StringComparison.Ordinal))
                {
                    IVideoRendererFactory match = candidates[i];
                    candidates.RemoveAt(i);
                    candidates.Insert(0, match);
                    break;
                }
            }
        }

        // 兜底工厂恒在末位：偏好只作用于 DI 候选，不会把兜底提前。
        if (_options.FallbackFactory is { } createFallback)
        {
            try
            {
                if (createFallback() is { } fallback)
                    candidates.Add(fallback);
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "兜底渲染器工厂创建失败，忽略兜底候选。");
            }
        }

        foreach (IVideoRendererFactory factory in candidates)
        {
            Type factoryType = factory.GetType();
            if (_failedFactories.Contains(factoryType))
                continue;

            IVideoRenderer? renderer = null;
            IRendererHealth? health = null;
            Action? healthHandler = null;
            bool rejected = false;
            try
            {
                renderer = factory.Create();
                if (renderer is null)
                {
                    _logger?.LogWarning("渲染器工厂 {Factory} 返回了 null，跳过该候选。", factoryType.Name);
                    continue;
                }

                if (_options.RendererFilter is { } filter && !filter(renderer))
                {
                    rejected = true;
                    _logger?.LogDebug(
                        "渲染器 {Renderer}（{Factory}）不适用于本宿主，跳过且不触碰该实例。",
                        renderer.GetType().Name, factoryType.Name);
                    continue;
                }

                renderer.Attach(_host.RenderTarget);

                if (_options.TrackHealth && renderer is IRendererHealth rendererHealth)
                {
                    health = rendererHealth;
                    IVideoRenderer source = renderer;
                    healthHandler = () => OnRendererUnhealthy(source);
                    health.Unhealthy += healthHandler;
                }
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "渲染器工厂 {Factory} 创建或附加失败，回退到下一个候选。", factoryType.Name);
                if (renderer is not null && !rejected)
                {
                    if (health is not null && healthHandler is not null)
                    {
                        try
                        {
                            health.Unhealthy -= healthHandler;
                        }
                        catch (Exception unsubscribeEx)
                        {
                            _logger?.LogWarning(unsubscribeEx, "退订候选渲染器健康事件失败（继续清理）。");
                        }
                    }

                    CleanupCandidate(renderer);
                }

                continue;
            }

            _healthHandler = healthHandler;
            Volatile.Write(ref _renderer, renderer);
            Volatile.Write(ref _activeFactoryType, factoryType);

            try
            {
                _host.OnRendererChanged(renderer);
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "宿主 OnRendererChanged 回调抛出异常（已忽略）。");
            }

            RefreshFrameSubscription();
            _logger?.LogInformation(
                "渲染器链解析完成，激活渲染器 {Renderer}（{Factory}）。",
                renderer.GetType().Name, factoryType.Name);
            return true;
        }

        _logger?.LogError(
            "没有可用的 IVideoRendererFactory：候选 {Count} 个，已拉黑 {Failed} 个工厂。",
            candidates.Count, _failedFactories.Count);
        return false;
    }

    /// <summary>拆除当前渲染器：退订健康事件 → Detach → Dispose → 清空 → 通知宿主 → 收敛帧订阅。</summary>
    public void DetachRenderer()
    {
        IVideoRenderer? renderer = Volatile.Read(ref _renderer);
        if (renderer is null)
            return;

        Action? handler = _healthHandler;
        _healthHandler = null;
        if (handler is not null && renderer is IRendererHealth health)
        {
            try
            {
                health.Unhealthy -= handler;
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "退订渲染器健康事件失败（继续拆除）。");
            }
        }

        try
        {
            renderer.Detach();
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "渲染器 Detach 失败（继续释放）。");
        }

        try
        {
            renderer.Dispose();
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "渲染器 Dispose 失败（已忽略）。");
        }

        Volatile.Write(ref _renderer, null);
        Volatile.Write(ref _activeFactoryType, null);

        try
        {
            _host.OnRendererChanged(null);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "宿主 OnRendererChanged 回调抛出异常（已忽略）。");
        }

        RefreshFrameSubscription();
    }

    /// <summary>best-effort 清理一个已创建但未能安装的候选渲染器。</summary>
    private void CleanupCandidate(IVideoRenderer renderer)
    {
        try
        {
            renderer.Detach();
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "候选渲染器 Detach 失败（继续释放）。");
        }

        try
        {
            renderer.Dispose();
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "候选渲染器 Dispose 失败（已忽略）。");
        }
    }

    /// <summary>
    /// 渲染器自报不健康（可能在任意线程）：先按当前实例归属初判，再投递到 UI 线程复判，
    /// 拉黑其工厂类型并重建回退链。
    /// </summary>
    /// <param name="source">上报事件的渲染器实例（订阅时捕获）。</param>
    private void OnRendererUnhealthy(IVideoRenderer source)
    {
        if (!ReferenceEquals(source, Volatile.Read(ref _renderer)))
            return;

        _host.Post(() =>
        {
            if (_disposed || !ReferenceEquals(source, Volatile.Read(ref _renderer)))
                return;

            if (Volatile.Read(ref _activeFactoryType) is { } factoryType)
            {
                _failedFactories.Add(factoryType);
                _logger?.LogWarning("渲染器（{Factory}）运行期不健康，已拉黑并重建回退链。", factoryType.Name);
            }

            DetachRenderer();
            EnsureRenderer();
        });
    }
}
