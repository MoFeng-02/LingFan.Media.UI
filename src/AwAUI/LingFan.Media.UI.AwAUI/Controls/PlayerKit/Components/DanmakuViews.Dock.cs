using AwAUI.UI;

namespace LingFan.Media.UI.AwAUI;

internal static partial class DanmakuViews
{
    internal static Div BuildDock(DanmakuController controller)
    {
        var heading = new Div
        {
            Class = "dm-heading",
            Children =
            [
                new Span { Class = "dm-heading__mark" },
                new Text(controller.Localization.DanmakuHeading) { Class = "dm-heading__title" },
                new Span(controller.Localization.DanmakuCount(controller.Count.Value)) { Id = "dmCount", Class = "dm-heading__count" },
            ],
        };

        var actions = new Div
        {
            Class = "dm-actions",
            Children =
            [
                BuildToggleButton(controller, inline: false),
                BuildSettingsButton(controller, "lf-pill dm-settings-btn"),
            ],
        };

        return new Div
        {
            Class = "dm-dock",
            Children =
            [
                new Div { Class = "dm-dock__head", Children = [heading, actions] },
                BuildSettings(controller, showToggle: false),
                BuildComposer(controller),
            ],
        };
    }
}
