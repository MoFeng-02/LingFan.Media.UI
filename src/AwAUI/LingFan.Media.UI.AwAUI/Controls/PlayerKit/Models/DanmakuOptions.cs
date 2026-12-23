namespace LingFan.Media.UI.AwAUI;

/// <summary>弹幕组件的初始配置；弹幕条目、总数与输入上限全部由宿主注入。</summary>
public sealed record DanmakuOptions
{
    /// <summary>初始弹幕条目；不提供时为空列表。</summary>
    public IReadOnlyList<DanmakuItem> InitialItems { get; init; } = [];

    /// <summary>初始弹幕总数；不提供时等于 <see cref="InitialItems"/> 的条数。</summary>
    public int? InitialCount { get; init; }

    /// <summary>输入上限字符数，默认 40。</summary>
    public int MaxLength { get; init; } = DanmakuDefaults.DefaultMaxLength;

    /// <summary>初始弹幕层不透明度百分比（40 到 100），默认 92。</summary>
    public int InitialOpacity { get; init; } = DanmakuDefaults.DefaultInitialOpacity;

    /// <summary>初始字号档位。</summary>
    public DanmakuSize InitialSize { get; init; } = DanmakuSize.Standard;

    /// <summary>初始速度档位。</summary>
    public DanmakuSpeed InitialSpeed { get; init; } = DanmakuSpeed.Standard;

    /// <summary>初始显示区域。</summary>
    public DanmakuArea InitialArea { get; init; } = DanmakuArea.Half;

    /// <summary>初始是否开启弹幕。</summary>
    public bool InitiallyOn { get; init; } = true;
}
