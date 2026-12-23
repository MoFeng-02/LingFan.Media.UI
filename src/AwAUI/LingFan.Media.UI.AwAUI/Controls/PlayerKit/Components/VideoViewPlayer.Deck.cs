using AwAUI.UI;

namespace LingFan.Media.UI.AwAUI;

public sealed partial class VideoViewPlayer
{
    private Div BuildConsole(PlayerContent content, DanmakuController? danmaku, bool danmakuMode, PlayerEpisode episode)
    {
        string prefix = string.IsNullOrWhiteSpace(content.SeriesTitle) ? string.Empty : content.SeriesTitle + " · ";
        var episodeLabel = new Span(prefix + Localization.EpisodeBadge(episode));
        episodeLabel.Attributes["data-episode-label"] = string.Empty;
        var eyebrow = new Div
        {
            Class = "lf-eyebrow",
            Children =
            [
                new Div { Class = "lf-eyebrow__line" },
                episodeLabel,
            ],
        };

        var title = new Text(episode.Title) { Class = "lf-title" };
        title.Attributes["data-episode-title"] = string.Empty;
        var copy = new Div
        {
            Class = "lf-now__copy",
            Children = [eyebrow, title],
        };
        if (!string.IsNullOrWhiteSpace(episode.Description))
        {
            var description = new Text(episode.Description) { Class = "lf-desc" };
            description.Attributes["data-episode-desc"] = string.Empty;
            copy.Children.Add(description);
        }

        var deck = new Div { Class = "lf-deck", Ref = _deckRef };
        deck.AriaLabel = danmakuMode ? Localization.DanmakuDock : Localization.PlaybackDock;
        deck.Attributes["data-mode"] = danmakuMode ? "danmaku" : "playback";

        if (danmakuMode && danmaku is not null)
        {
            deck.Children.Add(DanmakuViews.BuildBar(danmaku, CloseDanmakuBar));
        }
        else
        {
            deck.Children.Add(BuildProgress());
            deck.Children.Add(BuildMeta());
            deck.Children.Add(BuildTray());
            deck.Children.Add(BuildTransport(danmaku));
        }

        return new Div
        {
            Class = "lf-console",
            Children =
            [
                new Div { Class = "lf-now", Children = [copy] },
                deck,
            ],
        };
    }

    private Div BuildMeta()
    {
        var now = new Text { Class = "lf-time__now", BindContent = () => PlayerDefaults.FormatTime(_player.Position.Value) };
        now.Attributes["data-now"] = string.Empty;
        var total = new Span(PlayerDefaults.FormatTime(_player.Duration.Value)) { Class = "lf-time__total" };
        total.Attributes["data-total"] = string.Empty;
        var time = new Div
        {
            Class = "lf-time",
            Children =
            [
                now,
                new Span("/") { Class = "lf-time__sep" },
                total,
            ],
        };
        time.Attributes["aria-hidden"] = "true";

        var meta = new Div { Class = "lf-progress-meta", Children = [time] };
        if (_player.Chapters.Count > 0)
        {
            var dot = new Div { Class = "lf-chapter__dot" };
            var label = new Text { BindContent = () => _player.Chapter.Label };
            label.Attributes["data-chapter"] = string.Empty;
            meta.Children.Add(new Div { Class = "lf-chapter", Children = [dot, label] });
        }
        return meta;
    }
}
