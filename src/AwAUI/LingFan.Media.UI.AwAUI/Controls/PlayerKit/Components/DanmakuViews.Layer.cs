using System.Globalization;
using AwAUI.UI;

namespace LingFan.Media.UI.AwAUI;

/// <summary>弹幕叠加层、输入行、设置面板、输入坞与播放栏弹幕栏的纯 C# 节点构造。</summary>
internal static partial class DanmakuViews
{
    internal static Div BuildLayer(DanmakuController controller, bool paused = false)
    {
        var layer = new Div
        {
            Id = "dmLayer",
            Class = "dm-layer",
            BindStyle = () => BuildLayerStyle(controller),
        };
        layer.Attributes["aria-hidden"] = "true";
        layer.Attributes["data-paused"] = paused ? "true" : null;
        layer.Attributes["data-on"] = controller.On.Value ? "true" : "false";
        layer.Attributes["data-area"] = DanmakuDefaults.CssKey(controller.Area.Value);

        foreach (DanmakuItem item in controller.ItemsState.Value)
            layer.Children.Add(BuildItem(controller, item));
        return layer;
    }

    private static string BuildLayerStyle(DanmakuController controller) => string.Create(
        CultureInfo.InvariantCulture,
        $"--dm-opacity: {controller.Opacity.Value / DanmakuDefaults.PercentScale:0.##}; --dm-font: {DanmakuDefaults.FontSize(controller.Size.Value)};"
        + $" --dm-speed: {DanmakuDefaults.SpeedFactor(controller.Speed.Value):0.###};");

    private static Div BuildItem(DanmakuController controller, DanmakuItem item)
    {
        string className = "dm-item";
        if (item.IsOwn)
            className += " dm-item--own";
        if (item.IsFresh)
            className += " dm-item--fresh";
        if (item.IsStill)
            className += " dm-item--still";

        string style = string.Create(
            CultureInfo.InvariantCulture,
            $"--lane: {item.Lane}; --delay: {item.DelaySeconds:0.###}s; --base-dur: {item.BaseDurationSeconds:0.###}s;");
        if (item.WideDelaySeconds is { } wide)
            style += string.Create(CultureInfo.InvariantCulture, $" --delay-wide: {wide:0.###}s;");

        var node = new Div { Key = item.Id, Class = className, Style = style };
        node.Attributes["data-lane"] = item.Lane.ToString(CultureInfo.InvariantCulture);
        if (item.IsFresh)
            node.OnAnimationEnd = _ => controller.RemoveItem(item.Id);
        if (item.IsAuthor)
            node.Children.Add(PlayerKitNodes.Inline(controller.Localization.DanmakuAuthor, "dm-item__author"));
        if (item.IsOwn)
            node.Children.Add(PlayerKitNodes.Inline(controller.Localization.DanmakuOwn, "dm-item__self"));
        node.Children.Add(PlayerKitNodes.Inline(item.Text));
        return node;
    }
}
