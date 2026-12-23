using AwAUI.UI;

namespace LingFan.Media.UI.AwAUI;

/// <summary>
/// 可嵌入播放舞台的弹幕叠加层：只渲染弹幕画布，不携带舞台或输入坞。
/// </summary>
/// <remarks>把同一个 <see cref="DanmakuController"/> 交给播放器或宿主，即可让弹幕与输入、设置共享状态。</remarks>
public sealed partial class DanmakuOverlay : Component
{
    /// <summary>弹幕状态控制器；为 null 时不渲染弹幕条目。</summary>
    public DanmakuController? Controller { get; set; }

    /// <summary>是否暂停弹幕飘过动画（组合播放器中跟随播放暂停态）。</summary>
    public bool Paused { get; set; }

    /// <inheritdoc/>
    protected override string? GlobalStyleSheet => PlayerKitResources.StyleSheet;

    /// <inheritdoc/>
    protected override bool PropsEqual(Component other) =>
        other is DanmakuOverlay overlay &&
        ReferenceEquals(overlay.Controller, Controller) &&
        overlay.Paused == Paused;

    /// <inheritdoc/>
    protected override void AdoptProps(Component other)
    {
        var overlay = (DanmakuOverlay)other;
        Controller = overlay.Controller;
        Paused = overlay.Paused;
    }

    /// <inheritdoc/>
    protected override Node Build() =>
        Controller is { } controller ? DanmakuViews.BuildLayer(controller, Paused) : new Div();
}
