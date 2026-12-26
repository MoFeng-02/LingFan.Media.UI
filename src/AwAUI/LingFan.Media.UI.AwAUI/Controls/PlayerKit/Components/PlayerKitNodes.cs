using System.Globalization;
using AwAUI.Svg;
using AwAUI.UI;

namespace LingFan.Media.UI.AwAUI;

/// <summary>播放器部件共用的节点构造与命中判定辅助。</summary>
internal static class PlayerKitNodes
{
    internal static Svg Icon(SvgDocument document, string? extraClass = null) => new()
    {
        Document = document,
        Class = extraClass is null ? "lf-icon" : "lf-icon " + extraClass,
    };

    internal static Span Inline(string text, string? className = null)
    {
        var span = new Span(text);
        if (className is not null)
            span.Class = className;
        return span;
    }

    internal static Div StageChrome(MediaState state, PlayerContent? content, PlayerLocalization localization)
    {
        var context = new Div
        {
            Class = "lf-stage__context",
            Children =
            [
                new Div
                {
                    Class = "lf-stage__live",
                    Children =
                    [
                        new Div { Class = "lf-live-dot" },
                        new Span(localization.StatusText(state)),
                    ],
                },
            ],
        };

        string? category = string.IsNullOrWhiteSpace(content?.Category) ? null : content.Category;
        string? series = string.IsNullOrWhiteSpace(content?.SeriesTitle) ? null : content.SeriesTitle;
        if (category is not null || series is not null)
        {
            var crumb = new Div { Class = "lf-stage__crumb" };
            if (category is not null)
            {
                crumb.Children.Add(Inline(category, "lf-stage__crumb-type"));
                if (series is not null)
                    crumb.Children.Add(Inline("/", "lf-stage__crumb-sep"));
            }
            if (series is not null)
                crumb.Children.Add(Inline(series));
            context.Children.Add(crumb);
        }

        var top = new Div { Class = "lf-stage__top", Children = [context] };
        if (!string.IsNullOrWhiteSpace(content?.Badge))
        {
            top.Children.Add(new Div
            {
                Class = "lf-stage__badges",
                Children = [Inline(content.Badge, "lf-stage__badge")],
            });
        }
        return top;
    }

    internal static Div Toast(string id, string? message)
    {
        var toast = new Div
        {
            Id = id,
            Class = "lf-toast",
            Children = [new Text(message ?? string.Empty)],
        };
        toast.Attributes["role"] = "status";
        toast.Attributes["aria-live"] = "polite";
        toast.Attributes["data-show"] = message is null ? "false" : "true";
        return toast;
    }

    internal static bool IsInside(Element? node, Element? ancestor)
    {
        if (node is null || ancestor is null)
            return false;
        return ReferenceEquals(node, ancestor) || ancestor.IsInclusiveAncestorOf(node);
    }

    internal static bool IsEditableTarget(Element? target)
    {
        for (Element? node = target; node is not null; node = node.Parent)
        {
            if (node.Tag is "input" or "textarea")
                return true;
        }
        return false;
    }

    internal static bool IsButtonTarget(Element? target)
    {
        for (Element? node = target; node is not null; node = node.Parent)
        {
            if (node.Tag == "button")
                return true;
        }
        return false;
    }

    internal static string Invariant(double value, string format = "0.###") =>
        value.ToString(format, CultureInfo.InvariantCulture);

    internal static string Seconds(double value) => Invariant(value) + "s";
}
