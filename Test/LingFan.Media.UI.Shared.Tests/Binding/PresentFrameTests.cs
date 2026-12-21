using LingFan.Media.Abstractions;
using LingFan.Media.UI.Shared;

namespace LingFan.Media.UI.Shared.Tests;

// 帧投递判据：无渲染器时无操作、成功路径先 Present 后 OnFramePresented、渲染器异常吞并（ODE 静默、其它记日志）、
// 宿主钩子异常不影响后续帧、帧对象永不被 Dispose。
public class PresentFrameTests
{
    [Fact]
    public void PresentFrame_WithoutRenderer_IsNoOp()
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log);
        using var binder = new VideoViewBinder(host);
        VideoFrame frame = BinderTestKit.NewFrame();

        Action act = () => binder.PresentFrame(frame);

        act.Should().NotThrow();
        host.Presented.Should().BeEmpty();
        frame.IsDisposed.Should().BeFalse();
    }

    [Fact]
    public void PresentFrame_Success_PresentsThenNotifiesHostAndKeepsFrameAlive()
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log);
        var alpha = new AlphaFactory(log);
        using var binder = new VideoViewBinder(host, services: new FakeServices(alpha));
        binder.EnsureRenderer().Should().BeTrue();
        FakeRenderer renderer = alpha.LastCreated;
        VideoFrame frame = BinderTestKit.NewFrame();
        log.Clear();

        binder.PresentFrame(frame);

        renderer.PresentCount.Should().Be(1);
        renderer.PresentedFrames.Should().ContainSingle().Which.Should().BeSameAs(frame);
        host.Presented.Should().ContainSingle();
        host.Presented[0].Renderer.Should().BeSameAs(renderer);
        host.Presented[0].Frame.Should().BeSameAs(frame);
        log.Entries.Should().ContainInOrder("Alpha:Present", "Host:OnFramePresented");
        frame.IsDisposed.Should().BeFalse();
        ((SoftwareFrameResource)frame.Resource!).IsDisposed.Should().BeFalse();
    }

    [Fact]
    public void PresentFrame_ObjectDisposedException_IsSilentAndHostIsNotNotified()
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log);
        var alpha = new AlphaFactory(log);
        alpha.ConfigureRenderer = renderer => renderer.PresentException = new ObjectDisposedException("renderer");
        using var binder = new VideoViewBinder(host, services: new FakeServices(alpha));
        binder.EnsureRenderer().Should().BeTrue();
        FakeRenderer renderer = alpha.LastCreated;
        VideoFrame frame = BinderTestKit.NewFrame();

        Action act = () => binder.PresentFrame(frame);

        act.Should().NotThrow();
        renderer.PresentCount.Should().Be(1);
        host.Presented.Should().BeEmpty();
        frame.IsDisposed.Should().BeFalse();
    }

    [Fact]
    public void PresentFrame_OtherException_IsSwallowedAndNextFrameIsStillDelivered()
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log);
        var alpha = new AlphaFactory(log);
        alpha.ConfigureRenderer = renderer => renderer.PresentException = new InvalidOperationException("present failure");
        using var binder = new VideoViewBinder(host, services: new FakeServices(alpha));
        binder.EnsureRenderer().Should().BeTrue();
        FakeRenderer renderer = alpha.LastCreated;
        VideoFrame failing = BinderTestKit.NewFrame();

        Action act = () => binder.PresentFrame(failing);

        act.Should().NotThrow();
        renderer.PresentCount.Should().Be(1);
        host.Presented.Should().BeEmpty();
        failing.IsDisposed.Should().BeFalse();

        renderer.PresentException = null;
        VideoFrame next = BinderTestKit.NewFrame();
        binder.PresentFrame(next);

        renderer.PresentCount.Should().Be(2);
        host.Presented.Should().ContainSingle().Which.Frame.Should().BeSameAs(next);
    }

    [Fact]
    public void PresentFrame_HostHookThrows_DoesNotBreakSubsequentFrames()
    {
        var log = new BindingTestLog();
        var host = new FakeHost(log) { ThrowOnFramePresented = true };
        var alpha = new AlphaFactory(log);
        using var binder = new VideoViewBinder(host, services: new FakeServices(alpha));
        binder.EnsureRenderer().Should().BeTrue();
        FakeRenderer renderer = alpha.LastCreated;
        VideoFrame first = BinderTestKit.NewFrame();

        Action act = () => binder.PresentFrame(first);

        act.Should().NotThrow();
        host.Presented.Should().ContainSingle();
        first.IsDisposed.Should().BeFalse();

        host.ThrowOnFramePresented = false;
        VideoFrame second = BinderTestKit.NewFrame();
        binder.PresentFrame(second);

        renderer.PresentCount.Should().Be(2);
        host.Presented.Should().HaveCount(2);
        host.Presented[1].Frame.Should().BeSameAs(second);
        second.IsDisposed.Should().BeFalse();
    }
}
