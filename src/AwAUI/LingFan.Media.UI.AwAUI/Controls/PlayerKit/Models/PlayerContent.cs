using AwAUI.UI;

namespace LingFan.Media.UI.AwAUI;

/// <summary>一集播放内容的数据模型。</summary>
/// <param name="Number">集号文本（例如“01”），显示在标题眉标与辅助文案中。</param>
/// <param name="Title">分集标题。</param>
/// <param name="Description">分集说明，可为空。</param>
public sealed record PlayerEpisode(string Number, string Title, string Description = "");

/// <summary>章节定义：按总时长的比例定位刻度。</summary>
/// <param name="At">章节起点在总时长中的比例（0 到 1）。</param>
/// <param name="Title">章节标题。</param>
public sealed record PlayerChapter(double At, string Title);

/// <summary>播放块的内容数据：分集、章节、海报与展示文案，全部由宿主注入。</summary>
public sealed record PlayerContent
{
    /// <summary>系列名称；显示在眉标、舞台面包屑与无障碍标签中，可为空。</summary>
    public string SeriesTitle { get; init; } = string.Empty;

    /// <summary>内容分类；显示在舞台左上角面包屑中，可为空。</summary>
    public string? Category { get; init; }

    /// <summary>舞台右上角的徽标文本，可为空。</summary>
    public string? Badge { get; init; }

    /// <summary>分集列表；为空时播放块不渲染任何内容。</summary>
    public IReadOnlyList<PlayerEpisode> Episodes { get; init; } = [];

    /// <summary>章节列表；为空时不显示章节刻度与章节名。</summary>
    public IReadOnlyList<PlayerChapter> Chapters { get; init; } = [];

    /// <summary>舞台海报；为空时只显示舞台底色，由宿主在真实媒体接入时替换为视频呈现。</summary>
    public ImageSource? Poster { get; init; }
}

/// <summary>播放块的选项与初始状态；未设置的项使用通用默认值。</summary>
public sealed record PlayerSettings
{
    /// <summary>倍速档位；默认 0.75、1、1.25、1.5、2 倍。</summary>
    public IReadOnlyList<double> SpeedSteps { get; init; } = PlayerDefaults.DefaultSpeedSteps;

    /// <summary>清晰度选项标签；为空时不显示清晰度胶囊与托盘选项组。</summary>
    public IReadOnlyList<string> QualityOptions { get; init; } = [];

    /// <summary>画面比例选项标签；为空时不显示画面选项组。</summary>
    public IReadOnlyList<string> AspectOptions { get; init; } = [];

    /// <summary>初始分集下标；超出分集范围时夹取到有效范围。</summary>
    public int InitialEpisodeIndex { get; init; }
}
