using AwAUI.Svg;

namespace LingFan.Media.UI.AwAUI;

/// <summary>播放块与弹幕组件使用的 SVG 图标文档（24 网格、1.8 描边）。</summary>
internal static class PlayerKitIcons
{
    internal static readonly SvgDocument Play = Parse(
        "<path d=\"M8 5.3v13.4c0 .5.55.8.98.5l10.3-6.7c.4-.25.4-.83 0-1.08L8.98 4.8A.6.6 0 0 0 8 5.3Z\" fill=\"currentColor\" stroke=\"none\"/>");

    internal static readonly SvgDocument Pause = Parse(
        "<rect x=\"6.5\" y=\"5\" width=\"4\" height=\"14\" rx=\"1.4\" fill=\"currentColor\"/>"
        + "<rect x=\"13.5\" y=\"5\" width=\"4\" height=\"14\" rx=\"1.4\" fill=\"currentColor\"/>");

    internal static readonly SvgDocument Prev = Parse(
        "<path d=\"M6.8 6v12\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.9\" stroke-linecap=\"round\"/>"
        + "<path d=\"M18.4 6.6a.55.55 0 0 0-.84-.47l-8.1 5.4a.55.55 0 0 0 0 .94l8.1 5.4a.55.55 0 0 0 .84-.47V6.6Z\" fill=\"currentColor\" stroke=\"none\"/>");

    internal static readonly SvgDocument Next = Parse(
        "<path d=\"M17.2 6v12\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.9\" stroke-linecap=\"round\"/>"
        + "<path d=\"M5.6 6.6a.55.55 0 0 1 .84-.47l8.1 5.4a.55.55 0 0 1 0 .94l-8.1 5.4a.55.55 0 0 1-.84-.47V6.6Z\" fill=\"currentColor\" stroke=\"none\"/>");

    private const string RewindMarkup =
        "<path d=\"M5.1 5.2v4.5h4.5\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.8\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/>"
        + "<path d=\"M5.45 9.7a7.55 7.55 0 1 1 1.75 7.8\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.8\" stroke-linecap=\"round\"/>";

    internal static readonly SvgDocument Rewind = Parse(RewindMarkup);

    internal static readonly SvgDocument Forward = Parse(
        "<g transform=\"translate(24 0) scale(-1 1)\">" + RewindMarkup + "</g>");

    internal static readonly SvgDocument Volume = Parse(
        "<path d=\"M4 9.4h3.1l4.4-3.6v12.4l-4.4-3.6H4z\" fill=\"currentColor\" stroke=\"none\"/>"
        + "<path d=\"M15.2 9.1a4.1 4.1 0 0 1 0 5.8M17.8 6.7a7.5 7.5 0 0 1 0 10.6\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.8\" stroke-linecap=\"round\"/>");

    internal static readonly SvgDocument VolumeMuted = Parse(
        "<path d=\"M4 9.4h3.1l4.4-3.6v12.4l-4.4-3.6H4z\" fill=\"currentColor\" stroke=\"none\"/>"
        + "<path d=\"m15.4 9.2 5.2 5.2m0-5.2-5.2 5.2\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.8\" stroke-linecap=\"round\"/>");

    internal static readonly SvgDocument Sliders = Parse(
        "<path d=\"M4 7h5.5M13.5 7H20M4 12h1.5M9.5 12H20M4 17h8.5M16.5 17H20\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.8\" stroke-linecap=\"round\"/>"
        + "<circle cx=\"11.5\" cy=\"7\" r=\"2\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.8\"/>"
        + "<circle cx=\"7.5\" cy=\"12\" r=\"2\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.8\"/>"
        + "<circle cx=\"14.5\" cy=\"17\" r=\"2\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.8\"/>");

    internal static readonly SvgDocument Chevron = Parse(
        "<path d=\"m6 9 6 6 6-6\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/>");

    internal static readonly SvgDocument Danmaku = Parse(
        "<rect x=\"3.5\" y=\"5.5\" width=\"17\" height=\"12.5\" rx=\"3.6\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.8\"/>"
        + "<path d=\"M7.5 10h6.5M7.5 13.6h9.5\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.8\" stroke-linecap=\"round\"/>");

    internal static readonly SvgDocument Smile = Parse(
        "<circle cx=\"12\" cy=\"12\" r=\"8.5\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.8\"/>"
        + "<path d=\"M8.4 14.2c1 1.5 2.2 2.2 3.6 2.2s2.6-.7 3.6-2.2\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.8\" stroke-linecap=\"round\"/>"
        + "<circle cx=\"9\" cy=\"10\" r=\"1\" fill=\"currentColor\"/>"
        + "<circle cx=\"15\" cy=\"10\" r=\"1\" fill=\"currentColor\"/>");

    internal static readonly SvgDocument Close = Parse(
        "<path d=\"m6.5 6.5 11 11m0-11-11 11\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.9\" stroke-linecap=\"round\"/>");

    private static SvgDocument Parse(string body) => SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" fill=\"none\">" + body + "</svg>",
        SvgParseOptions.Default);
}
