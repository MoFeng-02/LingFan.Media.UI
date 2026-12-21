using LingFan.Media.Abstractions;
using LingFan.Media.UI.Shared;

namespace LingFan.Media.UI.Shared.Tests;

// 渲染器回退链判据：候选顺序/偏好/过滤/兜底、Create+Attach 失败清理与回退、健康拉黑与迟到事件归属、
// 拆除固定顺序与异常吞并、Dispose 幂等。期望来自设计稿 05 的 5.3 至 5.4 节行为规范。
public class RendererChainResolutionTests
{
    [Fact]
    public void EnsureRenderer_RegistrationOrder_TriesFactoriesInOrderAndStopsAtFirstSuccess()
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log);
        var alpha = new AlphaFactory(log);
        var beta = new BetaFactory(log);
        using var binder = new VideoViewBinder(host, services: new FakeServices(alpha, beta));

        bool ok = binder.EnsureRenderer();

        ok.Should().BeTrue();
        alpha.CreateCount.Should().Be(1);
        beta.CreateCount.Should().Be(0);
        binder.Renderer.Should().BeSameAs(alpha.LastCreated);
        binder.ActiveFactoryType.Should().Be(typeof(AlphaFactory));
        alpha.LastCreated.AttachCount.Should().Be(1);
        alpha.LastCreated.AttachedTarget.Should().BeSameAs(host.RenderTarget);
        host.RendererChanges.Should().ContainSingle().Which.Should().BeSameAs(alpha.LastCreated);
        log.Entries.Should().ContainInOrder("AlphaFactory:Create", "Alpha:Attach", "Host:OnRendererChanged(Alpha)");
    }

    [Fact]
    public void EnsureRenderer_ReverseRegistrationOrder_TriesLastRegisteredFirst()
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log);
        var alpha = new AlphaFactory(log);
        var beta = new BetaFactory(log);
        var options = new VideoViewBinderOptions { ResolutionOrder = RendererResolutionOrder.ReverseRegistrationOrder };
        using var binder = new VideoViewBinder(host, options, services: new FakeServices(alpha, beta));

        binder.EnsureRenderer().Should().BeTrue();

        beta.CreateCount.Should().Be(1);
        alpha.CreateCount.Should().Be(0);
        binder.ActiveFactoryType.Should().Be(typeof(BetaFactory));
        log.Entries.Should().ContainInOrder("BetaFactory:Create", "Beta:Attach");
    }

    [Fact]
    public void EnsureRenderer_PreferredRenderer_MovesMatchingFactoryToFront()
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log);
        var alpha = new AlphaFactory(log);
        var beta = new BetaFactory(log);
        using var binder = new VideoViewBinder(host, services: new FakeServices(alpha, beta));

        binder.SetPreferredRenderer(typeof(Beta));
        binder.EnsureRenderer().Should().BeTrue();

        beta.CreateCount.Should().Be(1);
        alpha.CreateCount.Should().Be(0);
        binder.ActiveFactoryType.Should().Be(typeof(BetaFactory));
        binder.Renderer.Should().BeSameAs(beta.LastCreated);
    }

    [Fact]
    public void EnsureRenderer_PreferredRendererWithoutMatch_KeepsRegistrationOrder()
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log);
        var alpha = new AlphaFactory(log);
        var beta = new BetaFactory(log);
        using var binder = new VideoViewBinder(host, services: new FakeServices(alpha, beta));

        binder.SetPreferredRenderer(typeof(Gamma));
        binder.EnsureRenderer().Should().BeTrue();

        alpha.CreateCount.Should().Be(1);
        beta.CreateCount.Should().Be(0);
        binder.ActiveFactoryType.Should().Be(typeof(AlphaFactory));
    }

    [Fact]
    public void SetPreferredRenderer_WithExistingRenderer_DetachesThenRebuilds()
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log);
        var alpha = new AlphaFactory(log);
        var beta = new BetaFactory(log);
        using var binder = new VideoViewBinder(host, services: new FakeServices(alpha, beta));
        binder.EnsureRenderer().Should().BeTrue();
        FakeRenderer first = alpha.LastCreated;
        log.Clear();

        binder.SetPreferredRenderer(typeof(Beta));

        first.DetachCount.Should().Be(1);
        first.DisposeCount.Should().Be(1);
        first.UnhealthyUnsubscribeCount.Should().Be(1);
        beta.CreateCount.Should().Be(1);
        binder.Renderer.Should().BeSameAs(beta.LastCreated);
        binder.ActiveFactoryType.Should().Be(typeof(BetaFactory));
        host.RendererChanges.Should().HaveCount(3);
        host.RendererChanges[0].Should().BeSameAs(first);
        host.RendererChanges[1].Should().BeNull();
        host.RendererChanges[2].Should().BeSameAs(beta.LastCreated);
        log.Entries.Should().ContainInOrder(
            "Alpha:Unhealthy-=", "Alpha:Detach", "Alpha:Dispose", "Host:OnRendererChanged(null)",
            "BetaFactory:Create", "Beta:Attach", "Host:OnRendererChanged(Beta)");
    }

    [Fact]
    public void EnsureRenderer_ExistingRenderer_ReturnsFalseWithoutCreatingAgain()
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log);
        var alpha = new AlphaFactory(log);
        using var binder = new VideoViewBinder(host, services: new FakeServices(alpha));

        binder.EnsureRenderer().Should().BeTrue();
        binder.EnsureRenderer().Should().BeFalse();

        alpha.CreateCount.Should().Be(1);
        alpha.LastCreated.AttachCount.Should().Be(1);
    }

    [Fact]
    public void EnsureRenderer_RendererFilterRejectsCandidate_DoesNotTouchItAndContinues()
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log);
        var alpha = new AlphaFactory(log);
        var beta = new BetaFactory(log);
        var options = new VideoViewBinderOptions
        {
            RendererFilter = renderer => renderer is not FakeRenderer { Label: "Alpha" },
        };
        using var binder = new VideoViewBinder(host, options, services: new FakeServices(alpha, beta));

        binder.EnsureRenderer().Should().BeTrue();

        FakeRenderer rejected = alpha.LastCreated;
        rejected.AttachCount.Should().Be(0);
        rejected.DetachCount.Should().Be(0);
        rejected.DisposeCount.Should().Be(0);
        rejected.UnhealthySubscribeCount.Should().Be(0);
        binder.Renderer.Should().BeSameAs(beta.LastCreated);

        // 被过滤的候选不拉黑：重建时仍会创建并被再次过滤，然后落到 Beta。
        binder.DetachRenderer();
        binder.EnsureRenderer().Should().BeTrue();
        alpha.CreateCount.Should().Be(2);
        binder.Renderer.Should().BeSameAs(beta.LastCreated);
    }

    [Fact]
    public void EnsureRenderer_FallbackFactory_IsAppendedLastAndEquivalentDiFactoryIsRemoved()
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log);
        var alpha = new AlphaFactory(log);
        var diFallback = new FallbackFactory(log);
        var beta = new BetaFactory(log);
        var optionFallback = new FallbackFactory(log);
        alpha.ConfigureRenderer = renderer => renderer.AttachException = new NotSupportedException();
        beta.ConfigureRenderer = renderer => renderer.AttachException = new NotSupportedException();
        var options = new VideoViewBinderOptions
        {
            IsFallbackFactory = factory => factory is FallbackFactory,
            FallbackFactory = () => optionFallback,
        };
        using var binder = new VideoViewBinder(host, options, services: new FakeServices(alpha, diFallback, beta));

        binder.EnsureRenderer().Should().BeTrue();

        diFallback.CreateCount.Should().Be(0);
        optionFallback.CreateCount.Should().Be(1);
        alpha.CreateCount.Should().Be(1);
        beta.CreateCount.Should().Be(1);
        binder.Renderer.Should().BeSameAs(optionFallback.LastCreated);
        binder.ActiveFactoryType.Should().Be(typeof(FallbackFactory));
        log.Entries.Should().ContainInOrder(
            "AlphaFactory:Create", "BetaFactory:Create", "FallbackFactory:Create", "Fallback:Attach");
    }

    [Fact]
    public void EnsureRenderer_PreferredTypeMatchingFallback_DoesNotMoveFallbackFromLast()
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log);
        var alpha = new AlphaFactory(log);
        var optionFallback = new FallbackFactory(log);
        var options = new VideoViewBinderOptions
        {
            IsFallbackFactory = factory => factory is FallbackFactory,
            FallbackFactory = () => optionFallback,
        };
        using var binder = new VideoViewBinder(host, options, services: new FakeServices(alpha));

        binder.SetPreferredRenderer(typeof(Fallback));
        binder.EnsureRenderer().Should().BeTrue();

        alpha.CreateCount.Should().Be(1);
        optionFallback.CreateCount.Should().Be(0);
        binder.ActiveFactoryType.Should().Be(typeof(AlphaFactory));
        log.Entries.Should().ContainInOrder("AlphaFactory:Create", "Alpha:Attach");
    }

    [Fact]
    public void EnsureRenderer_WithoutServices_UsesFallbackAsOnlyCandidate()
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log);
        var fallback = new FallbackFactory(log);
        using var binder = new VideoViewBinder(host, new VideoViewBinderOptions { FallbackFactory = () => fallback });

        binder.EnsureRenderer().Should().BeTrue();

        fallback.CreateCount.Should().Be(1);
        binder.Renderer.Should().BeSameAs(fallback.LastCreated);
        binder.ActiveFactoryType.Should().Be(typeof(FallbackFactory));
    }

    [Fact]
    public void EnsureRenderer_WithoutServicesOrFallback_ReturnsFalse()
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log);
        using var binder = new VideoViewBinder(host);

        binder.EnsureRenderer().Should().BeFalse();

        binder.Renderer.Should().BeNull();
        binder.ActiveFactoryType.Should().BeNull();
        host.RendererChanges.Should().BeEmpty();
    }

    [Fact]
    public void EnsureRenderer_AttachFailure_CleansUpCandidateAndFallsBack()
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log);
        var alpha = new AlphaFactory(log);
        var beta = new BetaFactory(log);
        alpha.ConfigureRenderer = renderer => renderer.AttachException = new NotSupportedException();
        using var binder = new VideoViewBinder(host, services: new FakeServices(alpha, beta));

        binder.EnsureRenderer().Should().BeTrue();

        FakeRenderer failed = alpha.LastCreated;
        failed.AttachCount.Should().Be(1);
        failed.DetachCount.Should().Be(1);
        failed.DisposeCount.Should().Be(1);
        failed.UnhealthySubscribeCount.Should().Be(0);
        binder.Renderer.Should().BeSameAs(beta.LastCreated);
        binder.ActiveFactoryType.Should().Be(typeof(BetaFactory));
        host.RendererChanges.Should().ContainSingle().Which.Should().BeSameAs(beta.LastCreated);
    }

    [Fact]
    public void EnsureRenderer_AllCandidatesFail_ReturnsFalseAndSwallowsCleanupExceptions()
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log);
        var alpha = new AlphaFactory(log);
        var beta = new BetaFactory(log);
        alpha.ConfigureRenderer = renderer =>
        {
            renderer.AttachException = new NotSupportedException();
            renderer.DetachException = new InvalidOperationException("detach failure");
            renderer.DisposeException = new InvalidOperationException("dispose failure");
        };
        beta.ConfigureRenderer = renderer => renderer.AttachException = new NotSupportedException();
        using var binder = new VideoViewBinder(host, services: new FakeServices(alpha, beta));

        bool ok = binder.EnsureRenderer();

        ok.Should().BeFalse();
        binder.Renderer.Should().BeNull();
        binder.ActiveFactoryType.Should().BeNull();
        host.RendererChanges.Should().BeEmpty();
        alpha.LastCreated.DetachCount.Should().Be(1);
        alpha.LastCreated.DisposeCount.Should().Be(1);
        beta.LastCreated.DetachCount.Should().Be(1);
        beta.LastCreated.DisposeCount.Should().Be(1);
    }

    [Fact]
    public void EnsureRenderer_ServiceResolutionThrows_TreatsCandidatesAsEmptyAndStillUsesFallback()
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log);
        var fallback = new FallbackFactory(log);
        var services = new FakeServices { ThrowOnGet = new InvalidOperationException("container failure") };
        using var binder = new VideoViewBinder(host, new VideoViewBinderOptions { FallbackFactory = () => fallback }, services: services);

        binder.EnsureRenderer().Should().BeTrue();

        fallback.CreateCount.Should().Be(1);
        binder.ActiveFactoryType.Should().Be(typeof(FallbackFactory));
    }

    [Fact]
    public void EnsureRenderer_ServiceResolutionThrowsWithoutFallback_ReturnsFalse()
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log);
        var services = new FakeServices { ThrowOnGet = new InvalidOperationException("container failure") };
        using var binder = new VideoViewBinder(host, services: services);

        binder.EnsureRenderer().Should().BeFalse();

        binder.Renderer.Should().BeNull();
    }

}
