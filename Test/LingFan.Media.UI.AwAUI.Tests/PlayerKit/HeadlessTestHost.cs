using AwAUI;
using AwAUI.Headless;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;

namespace LingFan.Media.UI.AwAUI.Tests;

/// <summary>Headless AwAUI 宿主：提供真实布局、直接绑定与输入事件，用于控件契约测试。</summary>
internal sealed class HeadlessTestHost : IDisposable
{
    private readonly SoftwareRenderBackend _renderer = new();

    internal HeadlessTestHost(Node root, int width = 1280, int height = 800, bool coarsePointer = false)
    {
        Platform = new HeadlessPlatform();
        if (coarsePointer)
            Platform.HeadlessSettings.SetPointerCapabilities(PointerCapability.Coarse, PointerCapability.Coarse);
        var options = new WindowOptions { Title = "test", Size = new Size(width, height) };
        var text = new DefaultTextEngine(SystemFonts.CreateCollection());
        Window = (HeadlessWindow)Platform.CreateWindow(options);
        Host = new UIHost(Window, _renderer, text, Platform.Dispatcher, Platform.HeadlessSettings, options);
        Clock = new ManualUIClock();
        Host.Root.Clock = Clock;
        Host.Mount(root);
        for (int i = 0; i < 3; i++)
        {
            Platform.RunFrame();
            Host.RunFrame();
        }
    }

    internal HeadlessPlatform Platform { get; }
    internal UIHost Host { get; }
    internal HeadlessWindow Window { get; }
    internal ManualUIClock Clock { get; }
    internal Element Root => Host.Root.RootElement;

    internal void Frame(int count = 1)
    {
        for (int i = 0; i < count; i++)
        {
            Clock.Advance(TimeSpan.FromMilliseconds(200));
            Platform.RunFrame();
        }
        Host.RunFrame();
    }

    internal Element? Find(string id) => FindById(Root, id);

    internal Element? FindByAttribute(string name, string value) => FindByAttribute(Root, name, value);

    internal Element? FindByClass(string className) => FindByClass(Root, className);

    internal void Click(Element element) => ClickPoint(Ratio(element, 0.5f, 0.5f));

    internal void ClickPoint(Point point)
    {
        Window.SendPointer(new RawPointerEvent(
            RawPointerEventType.Down, PointerType.Mouse, 1, point,
            PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.Zero, 1, 0, 0, false));
        Window.SendPointer(new RawPointerEvent(
            RawPointerEventType.Up, PointerType.Mouse, 1, point,
            PointerButtons.Left, PointerButtons.None, KeyModifiers.None, TimeSpan.Zero, 1, 0, 0, false));
        Frame();
    }

    internal static Point Ratio(Element element, float x, float y)
    {
        Rect rect = element.GetBoundingRect();
        return new Point((float)(rect.X + rect.Width * x), (float)(rect.Y + rect.Height * y));
    }

    internal static string? Attribute(Element? element, string name) => element?.GetAttribute(name);

    internal static string? Text(Element? element) => element?.TextContent;

    private static Element? FindById(Element? element, string id)
    {
        if (element is null)
            return null;
        if (element.Id == id)
            return element;
        foreach (Element child in element.ElementChildren)
        {
            Element? found = FindById(child, id);
            if (found is not null)
                return found;
        }
        return null;
    }

    private static Element? FindByAttribute(Element? element, string name, string value)
    {
        if (element is null)
            return null;
        if (element.GetAttribute(name) == value)
            return element;
        foreach (Element child in element.ElementChildren)
        {
            Element? found = FindByAttribute(child, name, value);
            if (found is not null)
                return found;
        }
        return null;
    }

    private static Element? FindByClass(Element? element, string className)
    {
        if (element is null)
            return null;
        if (element.HasClass(className))
            return element;
        foreach (Element child in element.ElementChildren)
        {
            Element? found = FindByClass(child, className);
            if (found is not null)
                return found;
        }
        return null;
    }

    public void Dispose()
    {
        Host.Dispose();
        _renderer.Dispose();
    }
}
