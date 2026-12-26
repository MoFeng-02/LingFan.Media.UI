using System.Text;
using AwAUI.UI;

namespace LingFan.Media.UI.AwAUI;

/// <summary>
/// 弹幕组件的状态机：开关、设置、输入校验、发送与弹幕条目管理。
/// </summary>
/// <remarks>
/// 控制器只持有 UI 状态与宿主注入的弹幕条目，不依赖具体舞台或播放器。
/// 组件挂载时通过 <see cref="Attach"/> 提供时钟，用于提示条与已发送弹幕的定时移除。
/// </remarks>
public sealed partial class DanmakuController
{
    private readonly Dictionary<string, IDisposable> _removalTimers = new();
    private UIClock? _clock;
    private IDisposable? _toastTimer;
    private int _nextLane;
    private int _nextId = 1;
    private readonly int _maxLength;
    private PlayerLocalization _localization = PlayerLocalization.Default;

    /// <summary>初始化弹幕控制器。</summary>
    /// <param name="options">初始配置与初始弹幕；为 null 时使用空条目与默认开关状态。</param>
    public DanmakuController(DanmakuOptions? options = null)
    {
        options ??= new DanmakuOptions();
        _maxLength = Math.Max(DanmakuDefaults.MinInputMaxLength, options.MaxLength);
        IReadOnlyList<DanmakuItem> items = options.InitialItems ?? [];
        On = new State<bool>(options.InitiallyOn);
        Count = new State<int>(options.InitialCount ?? items.Count);
        Opacity = new State<int>(Math.Clamp(options.InitialOpacity, DanmakuDefaults.MinOpacity, DanmakuDefaults.MaxOpacity));
        Size = new State<DanmakuSize>(options.InitialSize);
        Speed = new State<DanmakuSpeed>(options.InitialSpeed);
        Area = new State<DanmakuArea>(options.InitialArea);
        ItemsState = new State<IReadOnlyList<DanmakuItem>>([.. items]);
    }

    internal State<bool> On { get; }
    internal State<bool> SettingsOpen { get; } = new(false);
    internal State<int> Count { get; }
    internal State<int> Opacity { get; }
    internal State<DanmakuSize> Size { get; }
    internal State<DanmakuSpeed> Speed { get; }
    internal State<DanmakuArea> Area { get; }
    internal State<string> Input { get; } = new(string.Empty);
    internal State<string> Error { get; } = new(string.Empty);
    internal State<string?> Toast { get; } = new((string?)null);
    internal State<IReadOnlyList<DanmakuItem>> ItemsState { get; }
    internal Ref<Element> InputRef { get; } = new();
    internal Ref<Element> SettingsButtonRef { get; } = new();
    internal Ref<Element> SettingsPanelRef { get; } = new();
    internal Ref<Element> OpacitySliderRef { get; } = new();

    /// <summary>是否启用减少动态效果；组件挂载时读取平台设置写入。</summary>
    internal bool PrefersReducedMotion { get; set; }

    /// <summary>弹幕开关当前是否开启。</summary>
    public bool IsOn => On.Value;

    /// <summary>设置面板当前是否展开。</summary>
    public bool IsSettingsOpen => SettingsOpen.Value;

    /// <summary>当前弹幕总数（由初始总数开始，发送一条加一）。</summary>
    public int DanmakuCount => Count.Value;

    internal int MaxLength => _maxLength;

    /// <summary>弹幕层不透明度百分比（40 到 100）。</summary>
    public int OpacityPercent => Opacity.Value;

    /// <summary>当前字号档位。</summary>
    public DanmakuSize CurrentSize => Size.Value;

    /// <summary>当前速度档位。</summary>
    public DanmakuSpeed CurrentSpeed => Speed.Value;

    /// <summary>当前显示区域。</summary>
    public DanmakuArea CurrentArea => Area.Value;

    /// <summary>当前输入框内容。</summary>
    public string InputText => Input.Value;

    /// <summary>当前载入的弹幕集合。</summary>
    public IReadOnlyList<DanmakuItem> Items => ItemsState.Value;

    /// <summary>弹幕组件的界面文案表；默认简体中文，可在挂载前替换为其它语言。</summary>
    public PlayerLocalization Localization
    {
        get => _localization;
        set => _localization = value ?? PlayerLocalization.Default;
    }

    /// <summary>输入字符数（按 Unicode 标量值计）。</summary>
    internal int InputLength => CodePointLength(Input.Value);

    internal string ErrorMessage => Error.Value;

    internal bool LimitReached => InputLength >= _maxLength;

    internal bool SendDisabled => !IsOn || Input.Value.Trim().Length == 0 || InputLength > _maxLength;

    internal string HintMessage
    {
        get
        {
            string error = Error.Value;
            if (error.Length > 0)
                return error;
            if (!IsOn)
                return Localization.DanmakuHintDisabled;
            if (InputLength >= _maxLength)
                return Localization.DanmakuHintMaxLength(_maxLength);
            return Localization.DanmakuHintDefault;
        }
    }

    internal void Attach(UIClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        _clock = clock;
    }

    internal void Detach(UIClock clock)
    {
        if (!ReferenceEquals(_clock, clock))
            return;
        _clock = null;
        _toastTimer?.Dispose();
        _toastTimer = null;
        foreach (IDisposable timer in _removalTimers.Values)
            timer.Dispose();
        _removalTimers.Clear();
    }

    /// <summary>更新输入框内容，并清除上一次校验错误。</summary>
    /// <param name="value">新的输入内容。</param>
    public void SetInput(string value)
    {
        Input.Value = value ?? string.Empty;
        Error.Value = string.Empty;
    }

    /// <summary>提交当前输入；关闭、空内容或超过 40 字时不会发送，并在输入区显示内联错误。</summary>
    public void Submit()
    {
        if (!On.Peek())
            return;

        string raw = Input.Peek();
        int length = CodePointLength(raw);
        string trimmed = raw.Trim();

        if (length == 0 || trimmed.Length == 0)
        {
            Error.Value = Localization.DanmakuErrorEmpty;
            FocusInput();
            return;
        }

        if (length > _maxLength)
        {
            Error.Value = Localization.DanmakuErrorMaxLength(_maxLength);
            FocusInput();
            return;
        }

        Send(trimmed);
        Input.Value = string.Empty;
        Error.Value = string.Empty;
        ShowToast(Localization.DanmakuSent);
        FocusInput();
    }

    /// <summary>在输入光标处插入海浪表情；光标前非空白时自动补一个空格。</summary>
    public void InsertEmoji()
    {
        if (!On.Peek() || InputRef.Current is not InputElement element)
            return;

        string value = element.Value;
        int start = Math.Clamp(element.SelectionStart, 0, value.Length);
        int end = Math.Clamp(element.SelectionEnd, start, value.Length);
        bool needsSpace = start > 0 && !char.IsWhiteSpace(value[start - 1]);
        string insertion = Localization.DanmakuEmojiInsertion(needsSpace);
        string next = string.Concat(value.AsSpan(0, start), insertion, value.AsSpan(end));

        SetInput(next);
        int caret = start + insertion.Length;
        if (_clock is null)
            RestoreCaret(caret);
        else
            _clock.Schedule(TimeSpan.Zero, () => RestoreCaret(caret));
    }

    /// <summary>按标识移除一条弹幕并取消其定时移除。</summary>
    /// <param name="id">弹幕标识。</param>
    public void RemoveItem(string id)
    {
        if (_removalTimers.Remove(id, out IDisposable? timer))
            timer.Dispose();
        IReadOnlyList<DanmakuItem> current = ItemsState.Peek();
        if (current.Any(item => item.Id == id))
            ItemsState.Value = current.Where(item => item.Id != id).ToArray();
    }

    internal void ShowToast(string message)
    {
        Toast.Value = message;
        _toastTimer?.Dispose();
        _toastTimer = null;
        if (_clock is null)
            return;
        _toastTimer = _clock.Schedule(TimeSpan.FromMilliseconds(DanmakuDefaults.ToastDurationMs), () =>
        {
            _toastTimer = null;
            Toast.Value = null;
        });
    }

    private void Send(string text)
    {
        int laneCount = DanmakuDefaults.LaneCount(Area.Peek());
        int lane = _nextLane % laneCount;
        _nextLane++;

        string id = $"fresh-{_nextId++}";
        double baseDuration = Math.Max(
            DanmakuDefaults.MinFlowDurationSeconds,
            DanmakuDefaults.BaseFlowDurationSeconds
                + CodePointLength(text) * DanmakuDefaults.FlowSecondsPerCharacter);
        bool still = PrefersReducedMotion;
        var item = new DanmakuItem(id, lane, text, IsOwn: true, BaseDurationSeconds: baseDuration, IsFresh: !still, IsStill: still);

        ItemsState.Value = [.. ItemsState.Peek(), item];
        Count.Value = Count.Peek() + 1;

        int delayMs = still
            ? DanmakuDefaults.StillItemDurationMs
            : (int)Math.Round(
                (baseDuration * DanmakuDefaults.SpeedFactor(Speed.Peek())
                    + DanmakuDefaults.FlowPaddingSeconds) * DanmakuDefaults.MillisecondsPerSecond);
        if (_clock is not null)
        {
            _removalTimers[id] = _clock.Schedule(TimeSpan.FromMilliseconds(delayMs), () =>
            {
                _removalTimers.Remove(id);
                RemoveItem(id);
            });
        }
    }

    private void FocusInput()
    {
        if (InputRef.Current is InputElement input)
            input.Focus();
        else
            InputRef.Current?.Focus();
    }

    private void RestoreCaret(int caret)
    {
        if (InputRef.Current is not InputElement input)
            return;
        input.Focus();
        input.SetSelectionRange(caret, caret);
    }

    private static int CodePointLength(string value)
    {
        int length = 0;
        foreach (Rune _ in value.EnumerateRunes())
            length++;
        return length;
    }
}
