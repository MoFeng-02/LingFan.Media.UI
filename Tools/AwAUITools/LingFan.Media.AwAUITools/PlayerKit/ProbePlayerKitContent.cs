using System.Reflection;
using AwAUI.Svg;
using AwAUI.UI;
using LingFan.Media.UI.AwAUI;

namespace LingFan.Media.AwAUITools;

/// <summary>播放器控件探针的内容夹具：验证内容由宿主注入，并覆盖默认与精简两套配置。</summary>
internal static class ProbePlayerKitContent
{
    internal static readonly PlayerContent Sample = new()
    {
        SeriesTitle = "潮汐之间",
        Category = "纪录片",
        Badge = "4K · HDR",
        Episodes =
        [
            new("01", "起潮", "纪录片 · 潮水初涨，镜头沿着北岸的礁石缓缓展开。"),
            new("02", "雾港", "纪录片 · 雾把港口收进怀里，只有汽笛声辨认方向。"),
            new("03", "归航", "纪录片 · 海雾散去，一艘帆船驶回北岸。"),
            new("04", "潮线", "纪录片 · 潮线退去，留下一条通往明天的路。"),
        ],
        Chapters =
        [
            new(0, "潮生"),
            new(0.321, "远岸"),
            new(0.666, "归航"),
            new(0.91, "尾声"),
        ],
        Poster = LoadPoster(),
    };

    internal static readonly PlayerSettings SampleSettings = new()
    {
        InitialEpisodeIndex = 2,
        QualityOptions = ["4K", "1080P", "自动"],
        AspectOptions = ["适应", "填充", "原始"],
    };

    internal static readonly IReadOnlyList<DanmakuItem> SampleDanmaku =
    [
        new("sample-0", 0, "这一幕的光，像真的海。", IsAuthor: true, DelaySeconds: -10.1, WideDelaySeconds: -6, BaseDurationSeconds: 24),
        new("sample-1", 1, "灯塔一直在等那艘船。", DelaySeconds: -13, WideDelaySeconds: -8.3, BaseDurationSeconds: 26),
        new("sample-2", 2, "帆船回来的时候，鼻子一酸。", DelaySeconds: -11.8, WideDelaySeconds: -10, BaseDurationSeconds: 25),
        new("sample-3", 3, "我先来：归航这一段封神。", IsOwn: true, DelaySeconds: -14.9, WideDelaySeconds: -14, BaseDurationSeconds: 27),
        new("sample-4", 4, "4K 修复后，每一帧都能当壁纸。", DelaySeconds: -11.5, WideDelaySeconds: -14.3, BaseDurationSeconds: 23),
    ];

    internal static readonly PlayerContent Alternate = new()
    {
        SeriesTitle = "海滨电台",
        Category = "播客",
        Badge = "LIVE",
        Episodes =
        [
            new("12", "夜航", "没有海报、两章、少量选项的自定义内容。"),
        ],
        Chapters =
        [
            new(0, "开场"),
            new(0.5, "来信"),
        ],
    };

    internal static readonly PlayerSettings AlternateSettings = new()
    {
        SpeedSteps = [1, 1.5],
        QualityOptions = ["标准", "高清"],
        AspectOptions = ["适应"],
    };

    internal static readonly IReadOnlyList<DanmakuItem> AlternateDanmaku =
    [
        new("alt-0", 0, "自定义弹幕内容", DelaySeconds: -3, BaseDurationSeconds: 12),
    ];

    private static ImageSource LoadPoster()
    {
        Assembly assembly = typeof(ProbePlayerKitContent).Assembly;
        using Stream? stream = assembly.GetManifestResourceStream("LingFan.Media.AwAUITools.Assets.poster-tide.svg");
        if (stream is null)
            throw new InvalidOperationException("探针缺少内置海报资源。");
        using var reader = new StreamReader(stream);
        SvgDocument document = SvgDocument.Parse(reader.ReadToEnd(), SvgParseOptions.Default);
        return ImageSource.FromSvg(document);
    }
}
