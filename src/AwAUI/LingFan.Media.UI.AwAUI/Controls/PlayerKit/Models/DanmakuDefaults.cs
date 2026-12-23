namespace LingFan.Media.UI.AwAUI;

/// <summary>弹幕组件的初始数据、档位映射与文案。</summary>
internal static class DanmakuDefaults
{
    internal const int MinOpacity = 40;
    internal const int MaxOpacity = 100;
    internal const int ToastDurationMs = 1700;
    internal const int StillItemDurationMs = 4200;

    internal static readonly DanmakuSize[] SizeSteps = [DanmakuSize.Small, DanmakuSize.Standard, DanmakuSize.Large];
    internal static readonly DanmakuSpeed[] SpeedSteps = [DanmakuSpeed.Slow, DanmakuSpeed.Standard, DanmakuSpeed.Fast];
    internal static readonly DanmakuArea[] AreaSteps = [DanmakuArea.Top, DanmakuArea.Half, DanmakuArea.Full];

    internal static string CssKey(DanmakuSize value) => value switch
    {
        DanmakuSize.Small => "small",
        DanmakuSize.Large => "large",
        _ => "md",
    };

    internal static string Label(DanmakuSize value) => value switch
    {
        DanmakuSize.Small => "小",
        DanmakuSize.Large => "大",
        _ => "标准",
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

    internal static string Label(DanmakuSpeed value) => value switch
    {
        DanmakuSpeed.Slow => "慢",
        DanmakuSpeed.Fast => "快",
        _ => "标准",
    };

    internal static double SpeedFactor(DanmakuSpeed value) => value switch
    {
        DanmakuSpeed.Slow => 1.35,
        DanmakuSpeed.Fast => 0.72,
        _ => 1,
    };

    internal static string CssKey(DanmakuArea value) => value switch
    {
        DanmakuArea.Top => "top",
        DanmakuArea.Full => "full",
        _ => "half",
    };

    internal static string Label(DanmakuArea value) => value switch
    {
        DanmakuArea.Top => "顶部",
        DanmakuArea.Full => "全屏",
        _ => "半屏",
    };

    internal static int LaneCount(DanmakuArea value) => value switch
    {
        DanmakuArea.Top => 2,
        DanmakuArea.Half => 4,
        _ => 5,
    };
}
