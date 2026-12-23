using System.Globalization;
using AwAUI.UI;

namespace LingFan.Media.UI.AwAUI;

internal static partial class DanmakuViews
{
    internal static Div BuildSettings(DanmakuController controller, bool showToggle)
    {
        bool open = controller.SettingsOpen.Value;
        var root = new Div { Id = "dmSettings", Class = "dm-settings", Ref = controller.SettingsPanelRef };
        root.Attributes["data-open"] = open ? "true" : "false";

        var clip = new Div { Class = "dm-settings__clip" };
        var panel = new Div { Class = "dm-settings__panel" };
        clip.Children.Add(panel);
        root.Children.Add(clip);
        if (!open)
            return root;

        if (showToggle)
            panel.Children.Add(BuildGestureToggle(controller));

        panel.Children.Add(BuildOpacitySetting(controller));
        panel.Children.Add(BuildChipSetting(
            "字号", "dmSizeLabel", "data-set-size",
            controller.Size.Value, DanmakuDefaults.SizeSteps,
            DanmakuDefaults.Label, DanmakuDefaults.CssKey, controller.SetSize));
        panel.Children.Add(BuildChipSetting(
            "速度", "dmSpeedLabel", "data-set-speed",
            controller.Speed.Value, DanmakuDefaults.SpeedSteps,
            DanmakuDefaults.Label, DanmakuDefaults.CssKey, controller.SetSpeed));
        panel.Children.Add(BuildChipSetting(
            "显示区域", "dmAreaLabel", "data-set-area",
            controller.Area.Value, DanmakuDefaults.AreaSteps,
            DanmakuDefaults.Label, DanmakuDefaults.CssKey, controller.SetArea));
        return root;
    }

    internal static Button BuildSettingsButton(DanmakuController controller, string className)
    {
        bool open = controller.SettingsOpen.Value;
        var button = new Button
        {
            Id = "dmSettingsBtn",
            Class = className,
            Ref = controller.SettingsButtonRef,
            AriaLabel = open ? "收起弹幕设置" : "展开弹幕设置",
            OnClick = _ => controller.ToggleSettings(),
            Children =
            [
                PlayerKitNodes.Icon(PlayerKitIcons.Sliders, "lf-icon--16"),
                new Span("设置"),
                PlayerKitNodes.Icon(PlayerKitIcons.Chevron, "lf-icon--14 lf-pill__chev"),
            ],
        };
        button.Attributes["aria-expanded"] = open ? "true" : "false";
        button.Attributes["aria-controls"] = "dmSettings";
        return button;
    }

    internal static Button BuildToggleButton(DanmakuController controller, bool inline)
    {
        bool on = controller.On.Value;
        var button = new Button
        {
            Id = inline ? null : "dmToggle",
            Class = inline ? "dm-toggle dm-toggle--inline" : "dm-toggle",
            Role = Role.Switch,
            AriaLabel = "弹幕开关",
            OnClick = _ => controller.ToggleOn(),
            Children =
            [
                new Span
                {
                    Class = "dm-toggle__track",
                    Children = [new Span { Class = "dm-toggle__thumb" }],
                },
                new Span(on ? "已开启" : "已关闭"),
            ],
        };
        button.Attributes["aria-checked"] = on ? "true" : "false";
        return button;
    }

    private static Div BuildGestureToggle(DanmakuController controller)
    {
        return new Div
        {
            Class = "dm-setting dm-setting--wide dm-setting--toggle",
            Children =
            [
                new Div
                {
                    Class = "dm-setting__toggle-row",
                    Children =
                    [
                        new Span("显示弹幕") { Id = "dmToggleSettingLabel", Class = "dm-setting__label" },
                        BuildToggleButton(controller, inline: true),
                    ],
                },
            ],
        };
    }

    private static Div BuildOpacitySetting(DanmakuController controller)
    {
        var head = new Div
        {
            Class = "dm-setting__head",
            Children =
            [
                new Span("不透明度") { Id = "dmOpacityLabel", Class = "dm-setting__label" },
                new Text { Id = "dmOpacityValue", Class = "dm-setting__value", BindContent = () => $"{controller.Opacity.Value}%" },
            ],
        };

        var slider = new Div
        {
            Id = "dmOpacity",
            Class = "dm-range lf-slider",
            Ref = controller.OpacitySliderRef,
            BindStyle = () => BuildOpacityStyle(controller),
            TabIndex = 0,
            Role = Role.Slider,
            AriaLabel = "不透明度",
            OnPointerDown = controller.OnOpacityPointerDown,
            OnPointerMove = controller.OnOpacityPointerMove,
            OnPointerUp = controller.OnOpacityPointerUp,
            OnPointerCancel = controller.OnOpacityPointerUp,
            OnKeyDown = controller.OnOpacityKeyDown,
            Children =
            [
                new Div
                {
                    Class = "lf-slider__rail",
                    Children =
                    [
                        new Div { Class = "lf-slider__fill" },
                        new Div { Class = "lf-slider__thumb" },
                    ],
                },
            ],
        };
        slider.Attributes["aria-valuemin"] = DanmakuDefaults.MinOpacity.ToString();
        slider.Attributes["aria-valuemax"] = DanmakuDefaults.MaxOpacity.ToString();

        return new Div
        {
            Class = "dm-setting dm-setting--wide",
            Children = [head, slider],
        };
    }

    private static string BuildOpacityStyle(DanmakuController controller)
    {
        int opacity = controller.Opacity.Value;
        if (controller.OpacitySliderRef.Current is { } target)
        {
            target.SetAttributeOverride("aria-valuenow", opacity.ToString(CultureInfo.InvariantCulture));
            target.SetAttributeOverride("aria-valuetext", $"{opacity}%");
        }
        return string.Create(CultureInfo.InvariantCulture, $"--fill: {opacity}%;");
    }

    private static Div BuildChipSetting<T>(
        string title,
        string titleId,
        string dataAttribute,
        T selected,
        T[] steps,
        Func<T, string> labelOf,
        Func<T, string> keyOf,
        Action<T> onSelect)
    {
        var options = new Div { Class = "dm-options" };
        foreach (T value in steps)
        {
            T captured = value;
            var chip = new Button(labelOf(value))
            {
                Key = keyOf(value),
                Class = "lf-chip",
                OnClick = _ => onSelect(captured),
            };
            chip.Attributes[dataAttribute] = keyOf(value);
            chip.Attributes["aria-pressed"] = EqualityComparer<T>.Default.Equals(selected, value) ? "true" : "false";
            options.Children.Add(chip);
        }

        return new Div
        {
            Class = "dm-setting",
            Children =
            [
                new Span(title) { Id = titleId, Class = "dm-setting__label" },
                options,
            ],
        };
    }
}
