using LingFan.Media.Abstractions;
using LingFan.Media.UI.Shared;

namespace LingFan.Media.UI.Shared.Tests;

// 渲染器链生命周期判据：健康订阅与不健康拉黑重建、迟到事件归属、固定拆除顺序与异常吞并、Dispose 幂等、偏好重建。
public class RendererChainLifecycleTests
{
    [Fact]
    public void EnsureRenderer_TrackHealthTrue_SubscribesAndDetachUnsubscribesSavedDelegate()
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log);
        var alpha = new AlphaFactory(log);
        using var binder = new VideoViewBinder(host, services: new FakeServices(alpha));
        binder.EnsureRenderer().Should().BeTrue();
        FakeRenderer renderer = alpha.LastCreated;
        renderer.UnhealthySubscribeCount.Should().Be(1);

        binder.DetachRenderer();

        renderer.UnhealthyUnsubscribeCount.Should().Be(1);
        renderer.DetachCount.Should().Be(1);
        renderer.DisposeCount.Should().Be(1);
        binder.Renderer.Should().BeNull();
        binder.ActiveFactoryType.Should().BeNull();
        host.RendererChanges.Should().HaveCount(2);
        host.RendererChanges[1].Should().BeNull();
        log.Entries.Should().ContainInOrder("Alpha:Unhealthy-=", "Alpha:Detach", "Alpha:Dispose", "Host:OnRendererChanged(null)");
    }

    [Fact]
    public void EnsureRenderer_TrackHealthFalse_DoesNotSubscribeAndIgnoresUnhealthy()
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log);
        var alpha = new AlphaFactory(log);
        using var binder = new VideoViewBinder(host, new VideoViewBinderOptions { TrackHealth = false }, services: new FakeServices(alpha));
        binder.EnsureRenderer().Should().BeTrue();
        FakeRenderer renderer = alpha.LastCreated;

        renderer.UnhealthySubscribeCount.Should().Be(0);
        renderer.RaiseUnhealthy();

        host.PostedCount.Should().Be(0);
        binder.Renderer.Should().BeSameAs(renderer);
    }

    [Fact]
    public void Unhealthy_PostsToHost_StateUnchangedUntilDrain_ThenBlacklistsAndRebuilds()
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log);
        var alpha = new AlphaFactory(log);
        var beta = new BetaFactory(log);
        using var binder = new VideoViewBinder(host, services: new FakeServices(alpha, beta));
        binder.EnsureRenderer().Should().BeTrue();
        FakeRenderer first = alpha.LastCreated;

        first.RaiseUnhealthy();

        host.PostedCount.Should().Be(1);
        binder.Renderer.Should().BeSameAs(first);
        first.DetachCount.Should().Be(0);
        beta.CreateCount.Should().Be(0);

        host.Drain();

        binder.Renderer.Should().BeSameAs(beta.LastCreated);
        binder.ActiveFactoryType.Should().Be(typeof(BetaFactory));
        first.UnhealthyUnsubscribeCount.Should().Be(1);
        first.DetachCount.Should().Be(1);
        first.DisposeCount.Should().Be(1);
        log.Entries.Should().ContainInOrder(
            "Alpha:RaiseUnhealthy", "Host:Post",
            "Alpha:Unhealthy-=", "Alpha:Detach", "Alpha:Dispose", "Host:OnRendererChanged(null)",
            "BetaFactory:Create", "Beta:Attach", "Host:OnRendererChanged(Beta)");

        // Alpha 工厂已被拉黑：再次重建不会再创建它。
        binder.DetachRenderer();
        binder.EnsureRenderer().Should().BeTrue();
        alpha.CreateCount.Should().Be(1);
        beta.CreateCount.Should().Be(2);
        binder.ActiveFactoryType.Should().Be(typeof(BetaFactory));
    }

    [Fact]
    public void Unhealthy_LateEventFromOldRenderer_IsDroppedByOwnershipCheck()
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log);
        var alpha = new AlphaFactory(log);
        var beta = new BetaFactory(log);
        using var binder = new VideoViewBinder(host, services: new FakeServices(alpha, beta));
        binder.EnsureRenderer().Should().BeTrue();
        FakeRenderer oldRenderer = alpha.LastCreated;
        // 模拟退订未生效（例如渲染器在退订竞态中捕获了旧委托）：旧渲染器仍能触发回调。
        oldRenderer.IgnoreUnsubscribe = true;
        oldRenderer.RaiseUnhealthy();
        host.Drain();
        FakeRenderer current = beta.LastCreated;
        binder.Renderer.Should().BeSameAs(current);

        oldRenderer.RaiseUnhealthy();

        host.PostedCount.Should().Be(0);
        binder.Renderer.Should().BeSameAs(current);
        binder.ActiveFactoryType.Should().Be(typeof(BetaFactory));

        // 旧渲染器的迟到事件没有误拉黑 Beta：重建时仍可创建 Beta。
        binder.DetachRenderer();
        binder.EnsureRenderer().Should().BeTrue();
        beta.CreateCount.Should().Be(2);
        binder.ActiveFactoryType.Should().Be(typeof(BetaFactory));
    }

    [Fact]
    public void Unhealthy_DuringTeardown_QueuedEventDoesNotBlacklistNewRenderer()
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log);
        var alpha = new AlphaFactory(log);
        var beta = new BetaFactory(log);
        alpha.ConfigureRenderer = renderer =>
        {
            renderer.IgnoreUnsubscribe = true;
            renderer.OnDetach = renderer.RaiseUnhealthy;
        };
        using var binder = new VideoViewBinder(host, services: new FakeServices(alpha, beta));
        binder.EnsureRenderer().Should().BeTrue();
        FakeRenderer oldRenderer = alpha.LastCreated;

        oldRenderer.RaiseUnhealthy();
        host.Drain();

        binder.Renderer.Should().BeSameAs(beta.LastCreated);
        binder.ActiveFactoryType.Should().Be(typeof(BetaFactory));
        beta.CreateCount.Should().Be(1);
        // 拆除期间旧渲染器发出的 Unhealthy 已投递但被归属校验丢弃，Beta 未被拉黑。
        binder.DetachRenderer();
        binder.EnsureRenderer().Should().BeTrue();
        beta.CreateCount.Should().Be(2);
        binder.ActiveFactoryType.Should().Be(typeof(BetaFactory));
    }

    [Fact]
    public void DetachRenderer_UnsubscribesHealthThenDetachesThenDisposesThenNotifiesHostThenUnsubscribesFrames()
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log);
        var player = new FakePlayer("P", log);
        var alpha = new AlphaFactory(log);
        using var binder = new VideoViewBinder(host, services: new FakeServices(alpha));
        binder.SetPlayer(player);
        binder.EnsureRenderer().Should().BeTrue();
        player.FrameSubscriberCount.Should().Be(1);
        log.Clear();

        binder.DetachRenderer();

        IReadOnlyList<string> entries = log.Entries;
        int unsubscribeHealth = entries.ToList().IndexOf("Alpha:Unhealthy-=");
        int detach = entries.ToList().IndexOf("Alpha:Detach");
        int dispose = entries.ToList().IndexOf("Alpha:Dispose");
        int notify = entries.ToList().IndexOf("Host:OnRendererChanged(null)");
        int unsubscribeFrames = entries.ToList().IndexOf("P:Frame-=");
        unsubscribeHealth.Should().BeGreaterThanOrEqualTo(0);
        detach.Should().BeGreaterThan(unsubscribeHealth);
        dispose.Should().BeGreaterThan(detach);
        notify.Should().BeGreaterThan(dispose);
        unsubscribeFrames.Should().BeGreaterThan(notify);
        binder.Renderer.Should().BeNull();
        binder.ActiveFactoryType.Should().BeNull();
        player.FrameSubscriberCount.Should().Be(0);
    }

    [Fact]
    public void DetachRenderer_DetachAndDisposeThrow_StateStillClearedAndNoThrow()
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log);
        var alpha = new AlphaFactory(log);
        alpha.ConfigureRenderer = renderer =>
        {
            renderer.DetachException = new InvalidOperationException("detach failure");
            renderer.DisposeException = new InvalidOperationException("dispose failure");
        };
        using var binder = new VideoViewBinder(host, services: new FakeServices(alpha));
        binder.EnsureRenderer().Should().BeTrue();
        FakeRenderer renderer = alpha.LastCreated;

        Action act = () => binder.DetachRenderer();

        act.Should().NotThrow();
        renderer.UnhealthyUnsubscribeCount.Should().Be(1);
        renderer.DetachCount.Should().Be(1);
        renderer.DisposeCount.Should().Be(1);
        binder.Renderer.Should().BeNull();
        binder.ActiveFactoryType.Should().BeNull();
        host.RendererChanges.Should().HaveCount(2);
        host.RendererChanges[1].Should().BeNull();
    }

    [Fact]
    public void RebuildRenderer_DetachesCurrentAndCreatesFreshRenderer()
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log);
        var alpha = new AlphaFactory(log);
        using var binder = new VideoViewBinder(host, services: new FakeServices(alpha));
        binder.EnsureRenderer().Should().BeTrue();
        FakeRenderer first = alpha.LastCreated;

        binder.RebuildRenderer();

        first.DetachCount.Should().Be(1);
        first.DisposeCount.Should().Be(1);
        alpha.CreateCount.Should().Be(2);
        binder.Renderer.Should().BeSameAs(alpha.LastCreated);
        binder.Renderer.Should().NotBeSameAs(first);
    }

    [Fact]
    public void Dispose_IsIdempotent_CleansUpOnce_AndBlocksFurtherWork()
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log);
        var alpha = new AlphaFactory(log);
        var player = new FakePlayer("P", log);
        var binder = new VideoViewBinder(host, services: new FakeServices(alpha));
        binder.SetPlayer(player);
        binder.EnsureRenderer().Should().BeTrue();
        player.FrameSubscriberCount.Should().Be(1);
        FakeRenderer renderer = alpha.LastCreated;

        binder.Dispose();
        binder.Dispose();

        renderer.UnhealthyUnsubscribeCount.Should().Be(1);
        renderer.DetachCount.Should().Be(1);
        renderer.DisposeCount.Should().Be(1);
        player.FrameSubscriberCount.Should().Be(0);
        player.StateSubscriberCount.Should().Be(0);
        player.SubtitleSubscriberCount.Should().Be(0);
        binder.Player.Should().BeNull();
        binder.Renderer.Should().BeNull();
        binder.ActiveFactoryType.Should().BeNull();
        host.RendererChanges.Should().HaveCount(2);

        binder.EnsureRenderer().Should().BeFalse();
        alpha.CreateCount.Should().Be(1);
        VideoFrame frame = BinderTestKit.NewFrame();
        binder.PresentFrame(frame);
        renderer.PresentCount.Should().Be(0);
        frame.IsDisposed.Should().BeFalse();

        var other = new FakePlayer("Other");
        binder.SetPlayer(other);
        binder.Player.Should().BeNull();
        other.StateSubscriberCount.Should().Be(0);
        other.SubtitleSubscriberCount.Should().Be(0);
        other.FrameSubscriberCount.Should().Be(0);
    }

    [Fact]
    public void SetServices_DoesNotBuildUntilEnsureRendererIsCalled()
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log);
        var alpha = new AlphaFactory(log);
        using var binder = new VideoViewBinder(host);

        binder.SetServices(new FakeServices(alpha));

        alpha.CreateCount.Should().Be(0);
        binder.Renderer.Should().BeNull();
        binder.EnsureRenderer().Should().BeTrue();
        alpha.CreateCount.Should().Be(1);
    }
}
