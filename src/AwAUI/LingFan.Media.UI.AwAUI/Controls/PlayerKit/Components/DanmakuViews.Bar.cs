using AwAUI.UI;

namespace LingFan.Media.UI.AwAUI;

internal static partial class DanmakuViews
{
    internal static Div BuildBar(DanmakuController controller, Action onClose)
    {
        var bar = new Div { Id = "dmBar", Class = "dm-bar" };
        bar.Children.Add(BuildInputRow(controller, "dm-bar__composer"));
        bar.Children.Add(BuildSettings(controller, showToggle: true));

        var cancel = new Button
        {
            Id = "dmBarCancelBtn",
            Class = "dm-bar__cancel",
            AriaLabel = "取消并返回播放栏",
            OnClick = _ => onClose(),
            Children =
            [
                PlayerKitNodes.Icon(PlayerKitIcons.Close, "lf-icon--16"),
                new Span("取消"),
            ],
        };
        cancel.Attributes["title"] = "返回播放栏";

        var count = new Span($"{controller.Count.Value} 条弹幕") { Id = "dmCount", Class = "dm-bar__count" };
        var hint = new Span(controller.HintMessage) { Id = "dmHint", Class = "dm-bar__hint" };
        hint.Attributes["data-error"] = controller.ErrorMessage.Length > 0 ? "true" : null;

        var meta = new Div
        {
            Class = "dm-bar__meta",
            Children = [count, hint],
        };
        meta.Attributes["role"] = "status";
        meta.Attributes["aria-live"] = "polite";

        var actions = new Div
        {
            Class = "dm-bar__actions",
            Children =
            [
                cancel,
                meta,
                BuildSettingsButton(controller, "lf-pill dm-bar__settings"),
            ],
        };
        bar.Children.Add(actions);
        return bar;
    }
}
