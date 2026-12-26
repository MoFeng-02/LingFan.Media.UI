using System.Globalization;
using LingFan.Media.Abstractions;

namespace LingFan.Media.UI.AwAUI;

/// <summary>
/// 播放器与弹幕控件的界面文案表；默认简体中文，宿主可通过继承覆盖成员提供其它语言。
/// </summary>
/// <remarks>建议在控件挂载前设置；字符串属性返回当前用于显示或无障碍标签的文本。</remarks>
public partial class PlayerLocalization
{
    /// <summary>默认简体中文文案表。</summary>
    public static PlayerLocalization Default { get; } = new();

    private const string PlayerName = "视频播放器";
    private const string StageName = "可播放区域";
    private const string StatusPlaying = "正在播放";
    private const string StatusBuffering = "缓冲中";
    private const string StatusEnded = "播放结束";
    private const string StatusPaused = "已暂停";
    private const string AspectToastPrefix = "画面比例";

    /// <summary>播放控制组的无障碍名称。</summary>
    public virtual string PlaybackControls => "播放控制";

    /// <summary>进度条的无障碍名称。</summary>
    public virtual string PlaybackProgress => "播放进度";

    /// <summary>音量滑条与静音按钮使用的“音量”标签。</summary>
    public virtual string Volume => "音量";

    /// <summary>已静音提示与无障碍文本。</summary>
    public virtual string Muted => "已静音";

    /// <summary>静音按钮的无障碍名称。</summary>
    public virtual string Mute => "静音";

    /// <summary>取消静音按钮的无障碍名称。</summary>
    public virtual string Unmute => "取消静音";

    /// <summary>静音按钮的提示文本。</summary>
    public virtual string MuteHint => "静音 · M";

    /// <summary>取消静音按钮的提示文本。</summary>
    public virtual string UnmuteHint => "取消静音 · M";

    /// <summary>播放按钮与提示。</summary>
    public virtual string Play => "播放";

    /// <summary>暂停按钮与提示。</summary>
    public virtual string Pause => "暂停";

    /// <summary>播放按钮的快捷键提示。</summary>
    public virtual string PlayHint => "播放 · 空格";

    /// <summary>暂停按钮的快捷键提示。</summary>
    public virtual string PauseHint => "暂停 · 空格";

    /// <summary>继续播放按钮文本。</summary>
    public virtual string Resume => "继续播放";

    /// <summary>上一集按钮文本。</summary>
    public virtual string PreviousEpisode => "上一集";

    /// <summary>下一集按钮文本。</summary>
    public virtual string NextEpisode => "下一集";

    /// <summary>倍速选项组标题。</summary>
    public virtual string Speed => "倍速";

    /// <summary>清晰度选项组标题。</summary>
    public virtual string Quality => "清晰度";

    /// <summary>画面比例选项组标题。</summary>
    public virtual string Aspect => "画面";

    /// <summary>弹幕按钮文本。</summary>
    public virtual string Danmaku => "弹幕";

    /// <summary>打开弹幕栏按钮的无障碍名称。</summary>
    public virtual string OpenDanmakuBar => "打开弹幕栏";

    /// <summary>倍速胶囊按钮的无障碍名称。</summary>
    public virtual string ToggleSpeed => "切换播放倍速";

    /// <summary>清晰度胶囊按钮的无障碍名称。</summary>
    public virtual string ToggleQuality => "切换清晰度";

    /// <summary>更多菜单收起状态的文本。</summary>
    public virtual string More => "更多";

    /// <summary>更多菜单展开状态的文本。</summary>
    public virtual string Collapse => "收起";

    /// <summary>更多菜单按钮的提示文本。</summary>
    public virtual string MoreSettings => "更多播放设置";

    /// <summary>展开更多设置按钮的无障碍名称。</summary>
    public virtual string ExpandMoreSettings => "展开更多播放设置";

    /// <summary>收起更多设置按钮的无障碍名称。</summary>
    public virtual string CollapseMoreSettings => "收起更多播放设置";

    /// <summary>播放失败提示。</summary>
    public virtual string PlaybackError => "播放出错";

    /// <summary>播放命令失败提示。</summary>
    public virtual string PlaybackActionFailed => "播放操作失败";

    /// <summary>控制坞处于播放模式时的无障碍名称。</summary>
    public virtual string PlaybackDock => "播放控制坞";

    /// <summary>控制坞处于弹幕模式时的无障碍名称。</summary>
    public virtual string DanmakuDock => "弹幕控制坞";

    /// <summary>快退按钮、提示与结果提示。</summary>
    public virtual string Rewind => string.Create(
        CultureInfo.InvariantCulture, $"快退 {PlayerDefaults.SkipSeconds:0} 秒");

    /// <summary>快退按钮的快捷键提示。</summary>
    public virtual string RewindHint => string.Concat(Rewind, " · ←");

    /// <summary>快进按钮、提示与结果提示。</summary>
    public virtual string Forward => string.Create(
        CultureInfo.InvariantCulture, $"快进 {PlayerDefaults.SkipSeconds:0} 秒");

    /// <summary>快进按钮的快捷键提示。</summary>
    public virtual string ForwardHint => string.Concat(Forward, " · →");

    /// <summary>分集徽标文本。</summary>
    /// <param name="episode">当前分集。</param>
    /// <returns>仅包含集号的文本。</returns>
    public virtual string EpisodeBadge(PlayerEpisode episode) =>
        string.Create(CultureInfo.InvariantCulture, $"第 {episode.Number} 集");

    /// <summary>分集标题行文本。</summary>
    /// <param name="episode">当前分集。</param>
    /// <returns>包含集号与标题的文本。</returns>
    public virtual string EpisodeHeading(PlayerEpisode episode) =>
        string.Create(CultureInfo.InvariantCulture, $"第 {episode.Number} 集 {episode.Title}");

    /// <summary>分集切换提示。</summary>
    /// <param name="episode">当前分集。</param>
    /// <returns>包含集号与标题的提示文本。</returns>
    public virtual string EpisodeMeta(PlayerEpisode episode) =>
        string.Create(CultureInfo.InvariantCulture, $"第 {episode.Number} 集 · {episode.Title}");

    /// <summary>播放器的无障碍名称。</summary>
    /// <param name="seriesPrefix">已格式化的系列名前缀，可为空。</param>
    /// <param name="episode">当前分集。</param>
    /// <returns>完整无障碍名称。</returns>
    public virtual string PlayerAria(string seriesPrefix, PlayerEpisode episode) =>
        $"{PlayerName}：{seriesPrefix}{EpisodeHeading(episode)}";

    /// <summary>舞台区域的无障碍名称。</summary>
    /// <param name="seriesPrefix">已格式化的系列名前缀，可为空。</param>
    /// <param name="episode">当前分集。</param>
    /// <returns>完整无障碍名称。</returns>
    public virtual string StageAria(string seriesPrefix, PlayerEpisode episode) =>
        $"{StageName}：{seriesPrefix}{EpisodeHeading(episode)}";

    /// <summary>继续播放按钮的无障碍名称。</summary>
    /// <param name="title">当前分集标题。</param>
    /// <returns>包含标题的无障碍名称。</returns>
    public virtual string ResumeAria(string title) => $"{Resume} {title}";

    /// <summary>章节标签文本。</summary>
    /// <param name="number">从 1 开始的章节序号。</param>
    /// <param name="title">章节标题。</param>
    /// <returns>用于进度提示的章节标签。</returns>
    public virtual string ChapterLabel(int number, string title) =>
        string.Create(CultureInfo.InvariantCulture, $"第 {number} 章 · {title}");

    /// <summary>音量提示文本。</summary>
    /// <param name="percent">音量百分比整数。</param>
    /// <returns>用于提示条的音量文本。</returns>
    public virtual string VolumeToast(int percent) =>
        string.Create(CultureInfo.InvariantCulture, $"{Volume} {percent}%");

    /// <summary>倍速数值的显示文本。</summary>
    /// <param name="speed">倍速。</param>
    /// <returns>倍速胶囊上显示的文本。</returns>
    public virtual string SpeedValue(double speed) => PlayerDefaults.SpeedLabel(speed);

    /// <summary>倍速切换提示。</summary>
    /// <param name="speed">倍速。</param>
    /// <returns>用于提示条的倍速文本。</returns>
    public virtual string SpeedToast(double speed) => $"{Speed} {SpeedValue(speed)}";

    /// <summary>清晰度切换提示。</summary>
    /// <param name="label">清晰度选项标签。</param>
    /// <returns>用于提示条的清晰度文本。</returns>
    public virtual string QualityToast(string label) => $"{Quality} {label}";

    /// <summary>画面比例切换提示。</summary>
    /// <param name="label">画面比例选项标签。</param>
    /// <returns>用于提示条的画面比例文本。</returns>
    public virtual string AspectToast(string label) => $"{AspectToastPrefix} · {label}";

    /// <summary>将播放器状态转换为顶部状态文本。</summary>
    /// <param name="state">播放器状态。</param>
    /// <returns>状态文本。</returns>
    public virtual string StatusText(MediaState state) => state switch
    {
        MediaState.Playing => StatusPlaying,
        MediaState.Opening or MediaState.Buffering => StatusBuffering,
        MediaState.Error => PlaybackError,
        MediaState.Ended => StatusEnded,
        _ => StatusPaused,
    };
}
