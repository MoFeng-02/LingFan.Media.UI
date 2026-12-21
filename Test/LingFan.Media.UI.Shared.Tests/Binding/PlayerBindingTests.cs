using LingFan.Media.Abstractions;
using LingFan.Media.UI.Shared;

namespace LingFan.Media.UI.Shared.Tests;

// 播放器绑定判据：SetPlayer 的幂等与订阅切换、IsLoading 初始同步通知与状态映射（经 host.Post）、
// 迟到事件归属校验、帧订阅收敛（player + renderer + CanPresent）、字幕转发与解绑后退订。
public class PlayerBindingTests
{
    [Fact]
    public void SetPlayer_InitialSessionNull_NotifiesLoadingTrueSynchronouslyAndSubscribesStateAndSubtitle()
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log);
        var player = new FakePlayer("A", log);
        using var binder = new VideoViewBinder(host);

        binder.SetPlayer(player);

        binder.Player.Should().BeSameAs(player);
        binder.IsLoading.Should().BeTrue();
        host.LoadingValues.Should().Equal(new[] { true });
        host.PostedCount.Should().Be(0, "初始加载状态在 UI 线程同步通知，不经 Post");
        player.StateSubscriberCount.Should().Be(1);
        player.SubtitleSubscriberCount.Should().Be(1);
        player.FrameSubscriberCount.Should().Be(0);
    }

    [Fact]
    public void SetPlayer_InitialSessionNonNull_NotifiesLoadingFalse()
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log);
        var player = new FakePlayer("A", log) { Session = new FakeSession() };
        using var binder = new VideoViewBinder(host);

        binder.SetPlayer(player);

        binder.IsLoading.Should().BeFalse();
        host.LoadingValues.Should().Equal(new[] { false });
    }

    [Fact]
    public void SetPlayer_SameReferenceTwice_HasNoSideEffects()
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log);
        var player = new FakePlayer("A", log);
        using var binder = new VideoViewBinder(host);
        binder.SetPlayer(player);
        player.EmitState(MediaState.Playing);
        host.Drain();
        host.LoadingValues.Should().Equal(new[] { true, false });

        binder.SetPlayer(player);

        binder.Player.Should().BeSameAs(player);
        player.StateSubscriberCount.Should().Be(1);
        player.SubtitleSubscriberCount.Should().Be(1);
        host.LoadingValues.Should().Equal(new[] { true, false });
    }

    [Fact]
    public void SetPlayer_SwitchFromAToB_UnsubscribesAllOfAThenSubscribesB()
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log);
        var playerA = new FakePlayer("A", log);
        var playerB = new FakePlayer("B", log);
        var alpha = new AlphaFactory(log);
        using var binder = new VideoViewBinder(host, services: new FakeServices(alpha));
        binder.EnsureRenderer().Should().BeTrue();
        binder.SetPlayer(playerA);
        playerA.FrameSubscriberCount.Should().Be(1);
        host.LoadingValues.Should().Equal(new[] { true });

        binder.SetPlayer(playerB);

        playerA.StateSubscriberCount.Should().Be(0);
        playerA.SubtitleSubscriberCount.Should().Be(0);
        playerA.FrameSubscriberCount.Should().Be(0);
        playerB.StateSubscriberCount.Should().Be(1);
        playerB.SubtitleSubscriberCount.Should().Be(1);
        playerB.FrameSubscriberCount.Should().Be(1);
        binder.Player.Should().BeSameAs(playerB);
        binder.IsLoading.Should().BeTrue();
        host.LoadingValues.Should().Equal(new[] { true, true });

        // 已解绑的旧播放器再发事件不会进入绑定器。
        playerA.EmitState(MediaState.Opening);
        playerA.EmitSubtitle(new SubtitleFrame("stale", TimeSpan.Zero, TimeSpan.Zero));
        host.PostedCount.Should().Be(0);
        host.Subtitles.Should().BeEmpty();
    }

    [Fact]
    public void SetPlayer_Null_UnsubscribesAllAndLeavesLoadingUnchanged()
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log);
        var player = new FakePlayer("A", log);
        var alpha = new AlphaFactory(log);
        using var binder = new VideoViewBinder(host, services: new FakeServices(alpha));
        binder.EnsureRenderer().Should().BeTrue();
        binder.SetPlayer(player);
        player.FrameSubscriberCount.Should().Be(1);
        binder.IsLoading.Should().BeTrue();

        binder.SetPlayer(null);

        binder.Player.Should().BeNull();
        player.StateSubscriberCount.Should().Be(0);
        player.SubtitleSubscriberCount.Should().Be(0);
        player.FrameSubscriberCount.Should().Be(0);
        binder.IsLoading.Should().BeTrue("解绑不改 IsLoading");
        host.LoadingValues.Should().Equal(new[] { true });
    }

    [Theory]
    [InlineData(MediaState.Idle, false)]
    [InlineData(MediaState.Opening, true)]
    [InlineData(MediaState.Buffering, true)]
    [InlineData(MediaState.Playing, false)]
    [InlineData(MediaState.Paused, false)]
    [InlineData(MediaState.Stopped, false)]
    [InlineData(MediaState.Ended, false)]
    [InlineData(MediaState.Error, false)]
    public void SetPlayer_StateChanged_MapsAllStatesThroughHostPost(MediaState state, bool expectedLoading)
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log);
        var player = new FakePlayer("A", log);
        using var binder = new VideoViewBinder(host);
        binder.SetPlayer(player);
        host.LoadingValues.Clear();

        player.EmitState(state);

        host.PostedCount.Should().Be(1, "状态变化必须经 host.Post 投递");
        binder.IsLoading.Should().BeTrue("drain 前状态不应改变");
        host.LoadingValues.Should().BeEmpty("drain 前宿主不应收到通知");

        host.Drain();

        binder.IsLoading.Should().Be(expectedLoading);
        host.LoadingValues.Should().Equal(new[] { expectedLoading });
    }

    [Fact]
    public void SetPlayer_QueuedStateFromPreviousPlayer_IsIgnoredAfterSwitch()
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log);
        var playerA = new FakePlayer("A", log);
        var playerB = new FakePlayer("B", log);
        using var binder = new VideoViewBinder(host);
        binder.SetPlayer(playerA);
        playerA.EmitState(MediaState.Opening);
        host.PostedCount.Should().Be(1);
        host.LoadingValues.Should().Equal(new[] { true });

        // 旧播放器的状态回调尚未 drain 就切到新播放器。
        binder.SetPlayer(playerB);
        host.Drain();

        binder.Player.Should().BeSameAs(playerB);
        binder.IsLoading.Should().BeTrue();
        host.LoadingValues.Should().Equal(new[] { true, true }, "旧播放器的迟到回调被忽略，不应污染新绑定");
    }

    [Fact]
    public void SetPlayer_QueuedStateFromPreviousPlayer_IsIgnoredWhenNewPlayerIsNotLoading()
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log);
        var playerA = new FakePlayer("A", log);
        var playerB = new FakePlayer("B", log) { Session = new FakeSession() };
        using var binder = new VideoViewBinder(host);
        binder.SetPlayer(playerA);
        playerA.EmitState(MediaState.Buffering);
        binder.SetPlayer(playerB);
        binder.IsLoading.Should().BeFalse();

        host.Drain();

        binder.IsLoading.Should().BeFalse("旧播放器的迟到 Opening/Buffering 不能把新绑定改回加载中");
        host.LoadingValues.Should().Equal(new[] { true, false });
    }

    [Fact]
    public void SetPlayer_SubtitleReceived_ForwardsToHostAndStopsAfterUnbind()
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log);
        var player = new FakePlayer("A", log);
        using var binder = new VideoViewBinder(host);
        binder.SetPlayer(player);
        var subtitle = new SubtitleFrame("hello", TimeSpan.Zero, TimeSpan.FromSeconds(1));

        player.EmitSubtitle(subtitle);
        player.EmitSubtitle(null);

        host.Subtitles.Should().HaveCount(2);
        host.Subtitles[0].Should().BeSameAs(subtitle);
        host.Subtitles[1].Should().BeNull();

        binder.SetPlayer(null);
        player.EmitSubtitle(subtitle);

        host.Subtitles.Should().HaveCount(2, "解绑后不再转发字幕");
    }

    [Fact]
    public void RefreshFrameSubscription_ConvergesOnPlayerRendererAndCanPresent()
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log) { CanPresent = false };
        var player = new FakePlayer("P", log);
        var alpha = new AlphaFactory(log);
        using var binder = new VideoViewBinder(host, services: new FakeServices(alpha));
        binder.SetPlayer(player);
        binder.EnsureRenderer().Should().BeTrue();
        player.FrameSubscriberCount.Should().Be(0, "CanPresent=false 时不订阅");

        binder.RefreshFrameSubscription();
        player.FrameSubscriberCount.Should().Be(0);

        host.CanPresent = true;
        binder.RefreshFrameSubscription();
        player.FrameSubscriberCount.Should().Be(1);
        binder.RefreshFrameSubscription();
        player.FrameSubscriberCount.Should().Be(1, "重复收敛必须幂等");

        host.CanPresent = false;
        binder.RefreshFrameSubscription();
        player.FrameSubscriberCount.Should().Be(0);
        binder.RefreshFrameSubscription();
        player.FrameSubscriberCount.Should().Be(0);

        host.CanPresent = true;
        binder.RefreshFrameSubscription();
        player.FrameSubscriberCount.Should().Be(1);

        binder.DetachRenderer();
        player.FrameSubscriberCount.Should().Be(0);
    }

    [Fact]
    public void RefreshFrameSubscription_WithoutPlayer_DoesNotSubscribeUntilPlayerIsSet()
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log);
        var alpha = new AlphaFactory(log);
        var player = new FakePlayer("P", log);
        using var binder = new VideoViewBinder(host, services: new FakeServices(alpha));
        binder.EnsureRenderer().Should().BeTrue();

        binder.RefreshFrameSubscription();
        player.FrameSubscriberCount.Should().Be(0);

        binder.SetPlayer(player);

        player.FrameSubscriberCount.Should().Be(1);
    }
}
