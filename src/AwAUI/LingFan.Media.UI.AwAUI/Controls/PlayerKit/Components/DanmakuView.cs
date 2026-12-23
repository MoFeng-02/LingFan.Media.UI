using AwAUI.Platform;
using AwAUI.UI;

namespace LingFan.Media.UI.AwAUI;

/// <summary>
/// 独立弹幕组件：弹幕舞台 + 开关 / 设置 + 受控输入坞。
/// </summary>
/// <remarks>不传 <see cref="Controller"/> 时组件自建控制器；传入外部控制器可让多个视图共享同一份状态。</remarks>
public sealed partial class DanmakuView : Component
{
    private readonly DanmakuController _own = new();
    private readonly Ref<Element> _stageRef = new();
    private DanmakuController? _attached;

    /// <summary>可选的外部弹幕状态控制器；为 null 时使用组件内建控制器。</summary>
    public DanmakuController? Controller { get; set; }

    /// <summary>舞台展示内容（系列名、分类、徽标与海报）；为 null 时只保留弹幕层与输入坞。</summary>
    public PlayerContent? Content { get; set; }

    /// <inheritdoc/>
    protected override string? GlobalStyleSheet => PlayerKitResources.StyleSheet;

    /// <inheritdoc/>
    protected override bool PropsEqual(Component other) =>
        other is DanmakuView view &&
        ReferenceEquals(view.Controller, Controller) &&
        ReferenceEquals(view.Content, Content);

    /// <inheritdoc/>
    protected override void AdoptProps(Component other)
    {
        var view = (DanmakuView)other;
        Controller = view.Controller;
        Content = view.Content;
        if (IsMounted && Root is { } root)
            AttachController(Controller ?? _own, root);
    }

    /// <inheritdoc/>
    protected override void OnMount()
    {
        base.OnMount();
        if (Root is not { } root)
            return;
        AttachController(Controller ?? _own, root);
        root.Input.PreviewKeyDown += OnPreviewKeyDown;
        root.Input.PreviewPointerDown += OnPreviewPointerDown;
    }

    /// <inheritdoc/>
    protected override void OnUnmount()
    {
        if (Root is { } root)
        {
            root.Input.PreviewKeyDown -= OnPreviewKeyDown;
            root.Input.PreviewPointerDown -= OnPreviewPointerDown;
            if (_attached is not null && root.Clock is { } clock)
            {
                _attached.Detach(clock);
                _attached = null;
            }
        }
        base.OnUnmount();
    }

    /// <inheritdoc/>
    protected override Node Build()
    {
        DanmakuController controller = Controller ?? _own;
        PlayerContent? content = Content;
        bool on = controller.On.Value;
        var shell = new Div { Id = "dmShell", Class = "dm-shell" };
        shell.AriaLabel = controller.Localization.DanmakuComponentAria(content?.SeriesTitle);
        shell.Attributes["data-on"] = on ? "true" : "false";
        shell.Attributes["data-area"] = DanmakuDefaults.CssKey(controller.Area.Value);

        var stage = new Div { Id = "dmStage", Class = "lf-stage dm-stage", Ref = _stageRef };
        if (content?.Poster is { } poster)
        {
            stage.Children.Add(new Image
            {
                Class = "lf-stage__media",
                Source = poster,
                Alt = string.Empty,
            });
        }
        stage.Children.Add(new Div { Class = "lf-stage__wash" });
        stage.Children.Add(new Div { Class = "lf-stage__grain" });
        stage.Children.Add(PlayerKitNodes.StageChrome(MediaState.Playing, content, controller.Localization));
        stage.Children.Add(DanmakuViews.BuildLayer(controller));
        stage.Children.Add(PlayerKitNodes.Toast("dmToast", controller.Toast.Value));

        shell.Children.Add(stage);
        shell.Children.Add(DanmakuViews.BuildDock(controller));
        return shell;
    }

    private void AttachController(DanmakuController next, UIRoot root)
    {
        if (ReferenceEquals(_attached, next))
            return;
        if (_attached is not null && root.Clock is { } previousClock)
            _attached.Detach(previousClock);
        _attached = next;
        if (root.Clock is { } clock)
            next.Attach(clock);
        next.PrefersReducedMotion = root.Platform.Get<IReducedMotionPreference>()?.PrefersReducedMotion ?? false;
    }

    private void OnPreviewKeyDown(KeyEvent e)
    {
        if (e.DefaultPrevented || e.Key != KeyValues.Escape || _attached is not { } controller)
            return;
        if (!controller.SettingsOpen.Peek())
            return;
        controller.SetSettingsOpen(false);
        controller.SettingsButtonRef.Current?.Focus();
        e.PreventDefault();
        e.StopPropagation();
    }

    private void OnPreviewPointerDown(PointerEvent e)
    {
        if (_attached is not { } controller || !controller.SettingsOpen.Peek())
            return;
        if (PlayerKitNodes.IsInside(e.Target, controller.SettingsPanelRef.Current) ||
            PlayerKitNodes.IsInside(e.Target, controller.SettingsButtonRef.Current))
            return;
        controller.SetSettingsOpen(false);
    }
}
