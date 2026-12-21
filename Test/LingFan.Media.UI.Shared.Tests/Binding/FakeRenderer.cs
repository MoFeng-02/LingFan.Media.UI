using LingFan.Media.Abstractions;

namespace LingFan.Media.UI.Shared.Tests;

// 假渲染器：同时实现 IRendererHealth，可配置 Attach/Detach/Dispose/Present 抛异常与拆除时触发动作。
internal sealed class FakeRenderer : IVideoRenderer, IRendererHealth
{
    private readonly BindingTestLog _log;
    private Action? _unhealthy;

    public FakeRenderer(string label, BindingTestLog log)
    {
        Label = label;
        _log = log;
    }

    public string Label { get; }

    public bool IgnoreUnsubscribe { get; set; }

    public Exception? AttachException { get; set; }

    public Exception? DetachException { get; set; }

    public Exception? DisposeException { get; set; }

    public Exception? PresentException { get; set; }

    public Action? OnDetach { get; set; }

    public int AttachCount { get; private set; }

    public int DetachCount { get; private set; }

    public int DisposeCount { get; private set; }

    public int PresentCount { get; private set; }

    public int ClearCount { get; private set; }

    public int UnhealthySubscribeCount { get; private set; }

    public int UnhealthyUnsubscribeCount { get; private set; }

    public IRenderTarget? AttachedTarget { get; private set; }

    public bool IsAttached { get; private set; }

    public bool IsDisposed { get; private set; }

    public List<VideoFrame> PresentedFrames { get; } = new();

    public event Action? Unhealthy
    {
        add
        {
            _unhealthy += value;
            UnhealthySubscribeCount++;
            _log.Add($"{Label}:Unhealthy+=");
        }
        remove
        {
            UnhealthyUnsubscribeCount++;
            _log.Add($"{Label}:Unhealthy-=");
            if (!IgnoreUnsubscribe)
                _unhealthy -= value;
        }
    }

    public void RaiseUnhealthy()
    {
        _log.Add($"{Label}:RaiseUnhealthy");
        _unhealthy?.Invoke();
    }

    public void Attach(IRenderTarget target)
    {
        AttachCount++;
        _log.Add($"{Label}:Attach");
        if (AttachException is not null)
            throw AttachException;
        AttachedTarget = target;
        IsAttached = true;
    }

    public void Detach()
    {
        DetachCount++;
        _log.Add($"{Label}:Detach");
        if (DetachException is not null)
            throw DetachException;
        IsAttached = false;
        OnDetach?.Invoke();
    }

    public void Dispose()
    {
        DisposeCount++;
        _log.Add($"{Label}:Dispose");
        if (DisposeException is not null)
            throw DisposeException;
        IsDisposed = true;
    }

    public void Present(VideoFrame frame)
    {
        PresentCount++;
        _log.Add($"{Label}:Present");
        if (PresentException is not null)
            throw PresentException;
        PresentedFrames.Add(frame);
    }

    public void Clear()
    {
        ClearCount++;
        _log.Add($"{Label}:Clear");
    }

    public TimeSpan PresentationLatency => TimeSpan.Zero;

    public Task InitializeAsync(CancellationToken ct = default) => Task.CompletedTask;

    public ValueTask DisposeAsync()
    {
        Dispose();
        return ValueTask.CompletedTask;
    }
}
