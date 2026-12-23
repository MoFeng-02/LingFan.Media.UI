using AwAUI.UI;

namespace LingFan.Media.UI.AwAUI;

public sealed partial class VideoViewPlayer
{
    private static Div BuildOptionGroup<T>(
        string title,
        string className,
        string dataAttribute,
        int selectedIndex,
        IReadOnlyList<T> steps,
        Func<T, string> labelOf,
        Action<int> onSelect)
    {
        var options = new Div { Class = "lf-options" };
        for (int index = 0; index < steps.Count; index++)
        {
            T value = steps[index];
            int captured = index;
            string label = labelOf(value);
            var chip = new Button(label) { Key = index, Class = "lf-chip", OnClick = _ => onSelect(captured) };
            chip.Attributes[dataAttribute] = label;
            chip.Attributes["aria-pressed"] = index == selectedIndex ? "true" : "false";
            options.Children.Add(chip);
        }

        var group = new Div
        {
            Class = className,
            Role = Role.Group,
            AriaLabel = title,
            Children =
            [
                new Span(title) { Class = "lf-option-group__label" },
                options,
            ],
        };
        return group;
    }
}
