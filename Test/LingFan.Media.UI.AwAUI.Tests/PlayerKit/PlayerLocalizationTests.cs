using AwAUI.UI;
using LingFan.Media.Abstractions;
using DanmakuSizeEnum = LingFan.Media.UI.AwAUI.DanmakuSize;

namespace LingFan.Media.UI.AwAUI.Tests;

public sealed class PlayerLocalizationTests
{
    private sealed class EnglishLocalization : PlayerLocalization
    {
        public override string PlaybackControls => "Playback controls";
        public override string Play => "Play";
        public override string Pause => "Pause";
        public override string Resume => "Resume";
        public override string Mute => "Mute";
        public override string PlaybackDock => "Playback dock";
        public override string DanmakuDock => "Comments dock";
        public override string Speed => "Speed";
        public override string Danmaku => "Comments";
        public override string OpenDanmakuBar => "Open comments";
        public override string SpeedValue(double speed) => speed.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "x";
        public override string SpeedToast(double speed) => $"{Speed} {SpeedValue(speed)}";
        public override string DanmakuHeading => "Comments";
        public override string DanmakuCount(int count) => $"{count} comments";
        public override string DanmakuSend => "Post";
        public override string DanmakuPlaceholderOn => "Say something";
        public override string DanmakuHintDefault => "Comments scroll right to left";
        public override string DanmakuErrorEmpty => "Write first";
        public override string DanmakuSettings => "Options";
        public override string DanmakuSize => "Size";
        public override string DanmakuSizeLabel(DanmakuSize size) => size switch
        {
            DanmakuSizeEnum.Small => "Small",
            DanmakuSizeEnum.Large => "Large",
            _ => "Standard",
        };
    }

    [Fact]
    public void PlayerBlock_UsesInjectedLocalizationForControlsAndDanmakuMessages()
    {
        var localization = new EnglishLocalization();
        var player = new FakeMediaPlayer();
        player.Initialize(TimeSpan.FromSeconds(200), TimeSpan.Zero, MediaState.Playing, 0.7f);
        var controller = new DanmakuController(new DanmakuOptions { InitialCount = 3 })
        {
            Localization = localization,
        };
        using var host = new HeadlessTestHost(new VideoViewPlayer
        {
            Content = new PlayerContent
            {
                SeriesTitle = "Demo",
                Episodes = [new("01", "One")],
            },
            Settings = new PlayerSettings { QualityOptions = [], AspectOptions = [] },
            Player = player,
            Danmaku = controller,
            Localization = localization,
            AutoHideChrome = false,
        });

        host.FindByAttribute("data-action", "toggle")!.GetAttribute("aria-label").Should().Be("Pause");
        host.Find("volumeBtn")!.GetAttribute("aria-label").Should().Be("Mute");
        host.Find("speedBtn")!.TextContent.Should().Be("1x");
        host.Find("danmakuBtn")!.GetAttribute("aria-label").Should().Be("Open comments");
        host.FindByClass("lf-deck")!.GetAttribute("aria-label").Should().Be("Playback dock");

        host.Click(host.Find("speedBtn")!);
        host.Frame();
        host.Find("toast")!.TextContent.Should().Be("Speed 1.25x");

        host.Click(host.Find("danmakuBtn")!);
        host.Frame();
        host.FindByClass("lf-deck")!.GetAttribute("aria-label").Should().Be("Comments dock");
        host.Find("dmCount")!.TextContent.Should().Be("3 comments");
        host.Find("dmSettingsBtn")!.TextContent.Should().Contain("Options");
        host.Find("dmSend")!.TextContent.Should().Be("Post");
        host.Find("dmHint")!.TextContent.Should().Be("Comments scroll right to left");
        ((InputElement)host.Find("dmInput")!).Placeholder.Should().Be("Say something");

        controller.Submit();
        host.Frame();
        controller.ErrorMessage.Should().Be("Write first");
        host.Find("dmHint")!.TextContent.Should().Be("Write first");
    }
}
