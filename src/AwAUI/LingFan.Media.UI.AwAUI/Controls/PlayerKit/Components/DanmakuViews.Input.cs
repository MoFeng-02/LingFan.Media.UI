using AwAUI.UI;

namespace LingFan.Media.UI.AwAUI;

internal static partial class DanmakuViews
{
    internal static Div BuildInputRow(DanmakuController controller, string? extraClass = null)
    {
        bool on = controller.On.Value;
        bool hasError = controller.ErrorMessage.Length > 0;
        bool limitReached = controller.LimitReached;
        string inputText = controller.Input.Value;

        var field = new Div { Id = "dmField", Class = "dm-field" };
        field.Attributes["data-error"] = hasError ? "true" : null;
        field.Attributes["data-disabled"] = on ? null : "true";

        var input = new Input
        {
            Id = "dmInput",
            Class = "dm-input",
            Ref = controller.InputRef,
            Value = inputText,
            Placeholder = on ? controller.Localization.DanmakuPlaceholderOn : controller.Localization.DanmakuPlaceholderOff,
            Disabled = !on,
            AriaLabel = controller.Localization.DanmakuInputAria,
            OnInput = e => controller.SetInput(e.Value),
            OnChange = e => controller.SetInput(e.Value),
            OnSubmit = _ => controller.Submit(),
        };
        input.Attributes["autocomplete"] = "off";
        input.Attributes["aria-describedby"] = "dmHint";

        var counter = new Span($"{controller.InputLength} / {controller.MaxLength}");
        counter.Class = "dm-counter";
        counter.Attributes["id"] = "dmCounter";
        counter.Attributes["data-limit"] = limitReached ? "true" : null;

        var emoji = new Button
        {
            Id = "dmEmoji",
            Class = "dm-emoji",
            Disabled = !on,
            AriaLabel = controller.Localization.DanmakuEmojiAria,
            Children = [PlayerKitNodes.Icon(PlayerKitIcons.Smile, "lf-icon--20")],
            OnClick = _ => controller.InsertEmoji(),
        };
        emoji.Attributes["title"] = controller.Localization.DanmakuEmojiAria;

        field.Children.Add(input);
        field.Children.Add(counter);
        field.Children.Add(emoji);

        var send = new Button(controller.Localization.DanmakuSend)
        {
            Id = "dmSend",
            Class = "dm-send",
            Disabled = controller.SendDisabled,
            OnClick = _ => controller.Submit(),
        };

        var row = new Div
        {
            Id = "dmForm",
            Class = extraClass is null ? "dm-composer" : "dm-composer " + extraClass,
            Children = [field, send],
        };
        return row;
    }

    internal static Node BuildComposer(DanmakuController controller)
    {
        return new Div
        {
            Children =
            [
                BuildInputRow(controller),
                BuildHint(controller, showShortcut: true),
            ],
        };
    }

    internal static Div BuildHint(DanmakuController controller, bool showShortcut)
    {
        bool hasError = controller.ErrorMessage.Length > 0;
        var hint = new Div
        {
            Id = "dmHint",
            Class = "dm-hint",
            Children = [new Span(controller.HintMessage) { Class = "dm-hint__message", Id = "dmHintMessage" }],
        };
        hint.Attributes["role"] = "status";
        hint.Attributes["aria-live"] = "polite";
        hint.Attributes["data-error"] = hasError ? "true" : null;
        if (showShortcut)
            hint.Children.Add(new Span(controller.Localization.DanmakuEnterSend) { Class = "dm-hint__shortcut" });
        return hint;
    }
}
