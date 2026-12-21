namespace LingFan.Media.UI.Shared;

/// <summary>
/// 控件提供给 <see cref="VideoViewBinder"/> 的最小钩子集合。
/// </summary>
/// <remarks>
/// <para>协调器在 UI 线程或管线线程调用这些成员，实现方按各成员注释自行编组与保护。</para>
/// <para><see cref="RenderTarget"/>、<see cref="CanPresent"/>、<see cref="Post"/>、<see cref="SetLoading"/> 与
/// <see cref="OnRendererChanged"/> 由协调器在 UI 线程调用；<see cref="OnFramePresented"/> 在管线线程调用；
/// <see cref="OnSubtitleReceived"/> 与播放器事件同线程。</para>
/// </remarks>
public interface IVideoViewBinderHost
{
    /// <summary>渲染器 <see cref="IVideoRenderer.Attach"/> 的目标（通常是控件自身，实现 <see cref="IRenderTarget"/>）。</summary>
    IRenderTarget RenderTarget { get; }

    /// <summary>此刻是否允许接收视频帧（例如 AwAUI 的已挂载门控）。仅 UI 线程读写。</summary>
    bool CanPresent { get; }

    /// <summary>把动作投递到 UI 线程执行（宿主可直接调用 UI 线程调度器；已在 UI 线程时可同步执行）。</summary>
    /// <param name="action">要执行的动作。</param>
    void Post(Action action);

    /// <summary>加载状态变化（UI 线程）。</summary>
    /// <param name="isLoading">是否处于加载中。</param>
    void SetLoading(bool isLoading);

    /// <summary>渲染器已附加（非 <see langword="null"/>）或已拆除（<see langword="null"/>）。UI 线程。</summary>
    /// <param name="renderer">当前渲染器；拆除后为 <see langword="null"/>。</param>
    void OnRendererChanged(IVideoRenderer? renderer);

    /// <summary>一帧成功交给渲染器 <see cref="IVideoRenderer.Present"/> 之后调用。管线线程；不得在此触碰 UI 对象（需要时自行投递）。</summary>
    /// <param name="renderer">接收该帧的渲染器。</param>
    /// <param name="frame">只读借用的视频帧；钩子不得释放它。</param>
    void OnFramePresented(IVideoRenderer renderer, VideoFrame frame);

    /// <summary>字幕帧到达（与播放器事件同线程；宿主自行决定是否投递到 UI 线程）。</summary>
    /// <param name="subtitle">字幕帧；<see langword="null"/> 表示清除当前字幕。</param>
    void OnSubtitleReceived(SubtitleFrame? subtitle);
}
