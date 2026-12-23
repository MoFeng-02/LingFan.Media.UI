namespace LingFan.Media.UI.AwAUI;

/// <summary>弹幕组件的初始数据、档位映射与文案。</summary>
internal static class DanmakuDefaults
{
    internal const int MinOpacity = 40;
    internal const int MaxOpacity = 100;
    internal const int ToastDurationMs = 1700;
    internal const int StillItemDurationMs = 4200;
    internal const int DefaultMaxLength = 40;
    internal const int DefaultInitialOpacity = 92;
    internal const int OpacityKeyStep = 1;
    internal const int OpacityPageStep = 10;
    internal const int MinInputMaxLength = 1;
    internal const long NoPointerId = -1;
    internal const double DefaultBaseDurationSeconds = 24;
    internal const double MinFlowDurationSeconds = 16;
    internal const double BaseFlowDurationSeconds = 18;
    internal const double FlowSecondsPerCharacter = 0.35;
    internal const double FlowPaddingSeconds = 2;
    internal const double MillisecondsPerSecond = 1000;
    internal const double DefaultSpeedFactor = 1;
    internal const double SlowSpeedFactor = 1.35;
    internal const double FastSpeedFactor = 0.72;
    internal const double PercentScale = 100.0;
    internal const int TopLaneCount = 2;
    internal const int HalfLaneCount = 4;
    internal const int FullLaneCount = 5;

    internal static readonly DanmakuSize[] SizeSteps = [DanmakuSize.Small, DanmakuSize.Standard, DanmakuSize.Large];
    internal static readonly DanmakuSpeed[] SpeedSteps = [DanmakuSpeed.Slow, DanmakuSpeed.Standard, DanmakuSpeed.Fast];
    internal static readonly DanmakuArea[] AreaSteps = [DanmakuArea.Top, DanmakuArea.Half, DanmakuArea.Full];

    internal static string CssKey(DanmakuSize value) => value switch
    {
        DanmakuSize.Small => "small",
        DanmakuSize.Large => "large",
        _ => "md",
    };

    internal static string FontSize(DanmakuSize value) => value switch
    {
        DanmakuSize.Small => "14px",
        DanmakuSize.Large => "20px",
        _ => "16px",
    };

    internal static string CssKey(DanmakuSpeed value) => value switch
    {
        DanmakuSpeed.Slow => "slow",
        DanmakuSpeed.Fast => "fast",
        _ => "md",
    };

    internal static double SpeedFactor(DanmakuSpeed value) => value switch
    {
        DanmakuSpeed.Slow => SlowSpeedFactor,
        DanmakuSpeed.Fast => FastSpeedFactor,
        _ => DefaultSpeedFactor,
    };

    internal static string CssKey(DanmakuArea value) => value switch
    {
        DanmakuArea.Top => "top",
        DanmakuArea.Full => "full",
        _ => "half",
    };

    internal static int LaneCount(DanmakuArea value) => value switch
    {
        DanmakuArea.Top => TopLaneCount,
        DanmakuArea.Half => HalfLaneCount,
        _ => FullLaneCount,
    };
}
