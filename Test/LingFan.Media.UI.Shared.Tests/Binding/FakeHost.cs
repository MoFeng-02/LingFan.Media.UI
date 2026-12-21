using LingFan.Media.Abstractions;
using LingFan.Media.UI.Shared;

namespace LingFan.Media.UI.Shared.Tests;

// 假宿主：记录钩子调用与 Post 队列；队列由测试显式 Drain，用来验证「投递前状态不变」与迟到回调归属校验。
internal sealed class FakeHost : IVideoViewBinderHost
{
    private readonly BindingTestLog _log;
    private readonly Queue<Action> _posted = new();

    public FakeHost(BindingTestLog log) => _log = log;

    public IRenderTarget RenderTarget { get; } = new FakeRenderTarget();

    public bool CanPresent { get; set; } = true;

    public bool ThrowOnFramePresented { get; set; }

    public int PostedCount => _posted.Count;

    public List<bool> LoadingValues { get; } = new();

    public List<IVideoRenderer?> RendererChanges { get; } = new();

    public List<(IVideoRenderer Renderer, VideoFrame Frame)> Presented { get; } = new();

    public List<SubtitleFrame?> Subtitles { get; } = new();

    public void Post(Action action)
    {
        _log.Add("Host:Post");
        _posted.Enqueue(action);
    }

    public void SetLoading(bool isLoading)
    {
        LoadingValues.Add(isLoading);
        _log.Add($"Host:SetLoading({isLoading})");
    }

    public void OnRendererChanged(IVideoRenderer? renderer)
    {
        RendererChanges.Add(renderer);
        string name = renderer is FakeRenderer fake ? fake.Label : renderer?.GetType().Name ?? "null";
        _log.Add($"Host:OnRendererChanged({name})");
    }

    public void OnFramePresented(IVideoRenderer renderer, VideoFrame frame)
    {
        Presented.Add((renderer, frame));
        _log.Add("Host:OnFramePresented");
        if (ThrowOnFramePresented)
            throw new InvalidOperationException("host hook failure");
    }

    public void OnSubtitleReceived(SubtitleFrame? subtitle)
    {
        Subtitles.Add(subtitle);
        _log.Add("Host:OnSubtitleReceived");
    }

    public void Drain()
    {
        while (_posted.Count > 0)
            _posted.Dequeue()();
    }

    public void DrainOne() => _posted.Dequeue()();
}
