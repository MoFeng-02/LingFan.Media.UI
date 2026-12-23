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
    internal const double DefaultVolume = 1;
    internal const double DefaultPlaybackRate = 1;
    internal const double PercentScale = 100.0;
    internal const double VolumeKeyStep = 5;
    internal const double VolumePageStep = 10;
    internal const double ScrubKeyStepSeconds = 5;
    internal const double ScrubPageStepSeconds = 30;
    internal const long NoPointerId = -1;
    internal const int SecondsPerMinute = 60;
    internal const int SecondsPerHour = 3600;
    internal static readonly IReadOnlyList<double> DefaultSpeedSteps = Array.AsReadOnly(
        new double[] { 0.75, DefaultPlaybackRate, 1.25, 1.5, 2 });
    internal static readonly string SkipGlyph = ((int)SkipSeconds).ToString(CultureInfo.InvariantCulture);
    internal static readonly TimeSpan DesktopAutoHideDelay = TimeSpan.FromSeconds(2);
    internal static readonly TimeSpan TouchAutoHideDelay = TimeSpan.FromSeconds(3);

    internal static string SpeedLabel(double speed) =>
        string.Create(CultureInfo.InvariantCulture, $"{speed:0.0#}×");

    internal static double Clamp(double value, double min, double max) => Math.Min(max, Math.Max(min, value));

    internal static PlayerChapterInfo ChapterAt(
        IReadOnlyList<PlayerChapter> chapters,
        double time,
        double duration,
        PlayerLocalization localization)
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
        string label = string.IsNullOrEmpty(chapter.Title)
            ? string.Empty
            : localization.ChapterLabel(active + 1, chapter.Title);
        return new PlayerChapterInfo(active, chapter.Title, label);
    }

    internal static string FormatTime(double totalSeconds)
    {
        int seconds = Math.Max(0, (int)Math.Floor(totalSeconds));
        int hours = seconds / SecondsPerHour;
        int minutes = seconds % SecondsPerHour / SecondsPerMinute;
        int remainder = seconds % SecondsPerMinute;
        return hours > 0
            ? string.Create(CultureInfo.InvariantCulture, $"{hours}:{minutes:00}:{remainder:00}")
            : string.Create(CultureInfo.InvariantCulture, $"{minutes:00}:{remainder:00}");
    }
}
