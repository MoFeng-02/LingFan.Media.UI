using AwAUI.UI;

namespace LingFan.Media.UI.AwAUI;

public sealed partial class VideoViewPlayer
{
    private Div BuildStage(DanmakuController? danmaku, bool playing, PlayerContent content)
    {
        PlayerController player = _player;
        PlayerEpisode episode = player.Episode;
        var stage = new Div
        {
            Id = "stage",
            Class = "lf-stage",
            Ref = _stageRef,
            OnClick = e =>
            {
                OnStageClick();
                e.StopPropagation();
            },
        };
        string series = string.IsNullOrWhiteSpace(content.SeriesTitle) ? string.Empty : content.SeriesTitle + " ";
        stage.AriaLabel = Localization.StageAria(series, episode);
        stage.Attributes["data-aspect"] = player.AspectLabel;

        if (_stageFactory is { } factory)
        {
            stage.Children.Add(factory());
        }
        else if (content.Poster is { } poster)
        {
            stage.Children.Add(new Image
            {
                Class = "lf-stage__media",
                Source = poster,
                Alt = string.Empty,
            });
        }
        stage.Children.Add(new Div { Class = "lf-stage__wash" });
        stage.Children.Add(new Div { Class = "lf-stage__grain" });
        stage.Children.Add(PlayerKitNodes.StageChrome(player.PlaybackState.Value, content, Localization));

        if (danmaku is not null)
        {
            stage.Children.Add(new DanmakuOverlay { Controller = danmaku, Paused = !playing });
            stage.Children.Add(PlayerKitNodes.Toast("dmToast", danmaku.Toast.Value));
        }

        var resume = new Button
        {
            Id = "resumeBtn",
            Class = "lf-stage__resume",
            AriaLabel = Localization.ResumeAria(episode.Title),
            OnClick = e =>
            {
                e.StopPropagation();
                ResumePlayback();
                OnUserActivity();
            },
            Children =
            [
                new Span
                {
                    Class = "lf-stage__resume-icon",
                    Children = [PlayerKitNodes.Icon(PlayerKitIcons.Play)],
                },
                new Span(Localization.Resume),
            ],
        };
        stage.Children.Add(resume);
        stage.Children.Add(PlayerKitNodes.Toast("toast", player.Toast.Value));
        return stage;
    }
}
