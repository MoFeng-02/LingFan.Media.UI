using System.Globalization;

namespace LingFan.Media.UI.AwAUI;

/// <summary>某一时刻命中的章节信息。</summary>
internal readonly record struct PlayerChapterInfo(int Index, string Title, string Label);

/// <summary>播放块的行为常量与文本格式；不包含任何演示内容。</summary>
internal static class PlayerDefaults
{
    internal const double MuteThreshold = 0.001;
    internal const int ToastDurationMs = 1700;
    internal const double SkipSeconds = 10;
    internal static readonly TimeSpan DesktopAutoHideDelay = TimeSpan.FromSeconds(2);
    internal static readonly TimeSpan TouchAutoHideDelay = TimeSpan.FromSeconds(3);

    internal static string StatusText(MediaState state) => state switch
    {
        MediaState.Playing => "正在播放",
        MediaState.Opening or MediaState.Buffering => "缓冲中",
        MediaState.Error => "播放出错",
        MediaState.Ended => "播放结束",
        _ => "已暂停",
    };

    internal static string SpeedLabel(double speed) =>
        string.Create(CultureInfo.InvariantCulture, $"{speed:0.0#}×");

    internal static double Clamp(double value, double min, double max) => Math.Min(max, Math.Max(min, value));

    internal static PlayerChapterInfo ChapterAt(IReadOnlyList<PlayerChapter> chapters, double time, double duration)
    {
        if (chapters.Count == 0)
            return new PlayerChapterInfo(0, string.Empty, string.Empty);

        double ratio = duration > 0 ? Clamp(time / duration, 0, 1) : 0;
        int active = 0;
        for (int index = 0; index < chapters.Count; index++)
        {
            if (ratio >= chapters[index].At)
                active = index;
        }
        PlayerChapter chapter = chapters[active];
        string label = string.IsNullOrEmpty(chapter.Title) ? string.Empty : $"第 {active + 1} 章 · {chapter.Title}";
        return new PlayerChapterInfo(active, chapter.Title, label);
    }

    internal static string FormatTime(double totalSeconds)
    {
        int seconds = Math.Max(0, (int)Math.Floor(totalSeconds));
        int hours = seconds / 3600;
        int minutes = seconds % 3600 / 60;
        int remainder = seconds % 60;
        return hours > 0
            ? string.Create(CultureInfo.InvariantCulture, $"{hours}:{minutes:00}:{remainder:00}")
            : string.Create(CultureInfo.InvariantCulture, $"{minutes:00}:{remainder:00}");
    }
}
