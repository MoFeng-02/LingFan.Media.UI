using AwAUI.Platform;
using AwAUI.UI;
using LingFan.Media.Abstractions;

namespace LingFan.Media.UI.AwAUI.Tests;

public sealed class PlayerKitHeadlessTests
{
    private static PlayerContent Content() => new()
    {
        SeriesTitle = "Demo",
        Category = "Cat",
        Badge = "HDR",
        Episodes = [new("01", "One", "First episode")],
        Chapters = [new(0, "Start"), new(0.5, "Middle")],
    };

    private static PlayerSettings Settings() => new()
    {
        QualityOptions = ["HD", "SD"],
        AspectOptions = ["Fit", "Fill"],
    };

    private static FakeMediaPlayer Player(MediaState state = MediaState.Playing)
    {
        var player = new FakeMediaPlayer();
        player.Initialize(TimeSpan.FromSeconds(200), TimeSpan.FromSeconds(50), state, 0.7f);
        return player;
    }

    [Fact]
    public void PlayerBlock_WithoutContent_RendersNothing()
    {
        using var host = new HeadlessTestHost(new VideoViewPlayer());
        host.Find("player").Should().BeNull();
    }

    [Fact]
    public void PlayerBlock_MinimalContent_OmitsMissingOptionalChrome()
    {
        FakeMediaPlayer player = Player();
        using var host = new HeadlessTestHost(new VideoViewPlayer
        {
            Content = new PlayerContent { Episodes = [new("01", "Only")] },
            Player = player,
        });

        host.FindByClass("lf-title")!.TextContent.Should().Be("Only");
        host.FindByClass("lf-desc").Should().BeNull();
        host.FindByClass("lf-chapter").Should().BeNull();
        host.FindByClass("lf-stage__crumb").Should().BeNull();
        host.FindByClass("lf-stage__badge").Should().BeNull();
        host.Find("qualityBtn").Should().BeNull();
        host.FindByAttribute("data-action", "prev")!.IsDisabled.Should().BeTrue();
        host.FindByAttribute("data-action", "next")!.IsDisabled.Should().BeTrue();
    }

    [Fact]
    public void PlayerBlock_EpisodeNavigation_InvokesHostCallback()
    {
        FakeMediaPlayer player = Player();
        var selected = new List<PlayerEpisode>();
        using var host = new HeadlessTestHost(new VideoViewPlayer
        {
            Content = new PlayerContent
            {
                Episodes = [new("01", "First"), new("02", "Second")],
            },
            Player = player,
            EpisodeSelected = selected.Add,
        });

        host.Click(host.FindByAttribute("data-action", "next")!);
        host.Frame();
        selected.Should().ContainSingle(episode => episode.Title == "Second");
        host.FindByClass("lf-title")!.TextContent.Should().Be("Second");
        host.Click(host.FindByAttribute("data-action", "prev")!);
        host.Frame();
        selected.Should().HaveCount(2);
        selected[^1].Title.Should().Be("First");
    }

    [Fact]
    public void PlayerBlock_BindsPositionDurationAndBufferToCoreInterfaces()
    {
        FakeMediaPlayer player = Player();
        var buffer = new FakeBufferManager();
        buffer.SetBuffered(TimeSpan.FromSeconds(25));
        using var host = new HeadlessTestHost(new VideoViewPlayer
        {
            Content = Content(),
            Settings = Settings(),
            Player = player,
            Buffer = buffer,
        });

        host.Find("player")!.GetAttribute("data-playing").Should().Be("true");
        host.FindByClass("lf-time__now")!.TextContent.Should().Be("00:50");
        host.FindByClass("lf-time__total")!.TextContent.Should().Be("03:20");
        host.FindByClass("lf-chapter")!.TextContent.Should().Contain("第 1 章 · Start");

        Element track = host.FindByClass("lf-scrub__track")!;
        Element fill = host.FindByClass("lf-scrub__fill")!;
        Element buffered = host.FindByClass("lf-scrub__buffer")!;
        ((double)fill.GetBoundingRect().Width / track.GetBoundingRect().Width).Should().BeApproximately(0.25, 0.01);
        ((double)buffered.GetBoundingRect().Width / track.GetBoundingRect().Width).Should().BeApproximately(0.375, 0.01);

        player.Advance(TimeSpan.FromSeconds(10));
        host.Frame();
        host.FindByClass("lf-time__now")!.TextContent.Should().Be("01:00");
        host.Find("scrub")!.GetAttribute("aria-valuetext").Should().Be("01:00，第 1 章 · Start");
        ((double)fill.GetBoundingRect().Width / track.GetBoundingRect().Width).Should().BeApproximately(0.30, 0.01);

        buffer.SetBuffered(TimeSpan.FromSeconds(40));
        host.Frame();
        ((double)buffered.GetBoundingRect().Width / track.GetBoundingRect().Width).Should().BeApproximately(0.50, 0.01);
    }

    [Fact]
    public async Task PlayerBlock_ForwardsTransportAndVolumeCommandsToRealPlayer()
    {
        FakeMediaPlayer player = Player();
        using var host = new HeadlessTestHost(new VideoViewPlayer
        {
            Content = Content(),
            Settings = Settings(),
            Player = player,
        });

        host.Click(host.FindByAttribute("data-action", "toggle")!);
        player.Commands.Should().Contain("pause");
        player.State.Should().Be(MediaState.Paused);
        host.Find("player")!.GetAttribute("data-playing").Should().Be("false");

        host.Click(host.Find("resumeBtn")!);
        player.Commands[^1].Should().Be("play");
        player.State.Should().Be(MediaState.Playing);

        host.ClickPoint(HeadlessTestHost.Ratio(host.Find("scrub")!, 0.5f, 0.5f));
        player.Commands[^1].Should().Be("seek:100");
        host.FindByClass("lf-time__now")!.TextContent.Should().Be("01:40");

        host.ClickPoint(HeadlessTestHost.Ratio(host.Find("volumeRange")!, 0.25f, 0.5f));
        await WaitUntilAsync(() => Math.Abs(((double)player.Volume) - 0.25) < 0.01);
        ((double)player.Volume).Should().BeApproximately(0.25, 0.01);
        host.Find("volumeRange")!.GetAttribute("aria-valuetext").Should().Be("25%");

        host.Click(host.Find("volumeBtn")!);
        await WaitUntilAsync(() => player.IsMuted);
        player.IsMuted.Should().BeTrue();
        host.Click(host.Find("volumeBtn")!);
        await WaitUntilAsync(() => !player.IsMuted);
        player.IsMuted.Should().BeFalse();

        host.Click(host.Find("speedBtn")!);
        ((double)player.PlaybackRate).Should().BeApproximately(1.25, 0.001);
        host.Find("speedBtn")!.TextContent.Should().Be("1.25×");
    }

    [Fact]
    public async Task PlayerBlock_VolumeDragDoesNotBlockUiAndCoalescesPlayerWrites()
    {
        FakeMediaPlayer player = Player();
        player.VolumeWriteDelay = TimeSpan.FromMilliseconds(80);
        using var host = new HeadlessTestHost(new VideoViewPlayer
        {
            Content = Content(),
            Settings = Settings(),
            Player = player,
        });
        Element slider = host.Find("volumeRange")!;
        var start = HeadlessTestHost.Ratio(slider, 0.9f, 0.5f);
        var end = HeadlessTestHost.Ratio(slider, 0.2f, 0.5f);

        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        host.Window.SendPointer(new RawPointerEvent(
            RawPointerEventType.Down, PointerType.Mouse, 1, start,
            PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.Zero, 1, 0, 0, false));
        for (int step = 1; step <= 30; step++)
        {
            float ratio = 0.9f + (0.2f - 0.9f) * step / 30f;
            var position = HeadlessTestHost.Ratio(slider, ratio, 0.5f);
            host.Window.SendPointer(new RawPointerEvent(
                RawPointerEventType.Move, PointerType.Mouse, 1, position,
                PointerButtons.Left, PointerButtons.None, KeyModifiers.None, TimeSpan.Zero, 1, 0, 0, false));
        }
        host.Window.SendPointer(new RawPointerEvent(
            RawPointerEventType.Up, PointerType.Mouse, 1, end,
            PointerButtons.Left, PointerButtons.None, KeyModifiers.None, TimeSpan.Zero, 1, 0, 0, false));
        host.Frame();
        stopwatch.Stop();

        stopwatch.Elapsed.Should().BeLessThan(TimeSpan.FromMilliseconds(900));
        await WaitUntilAsync(() => Math.Abs(((double)player.Volume) - 0.2) < 0.02);
        await Task.Delay(60, TestContext.Current.CancellationToken);
        player.VolumeWrites.Should().BeLessThan(5);
        player.MuteWrites.Should().Be(0);
        slider.GetAttribute("aria-valuetext").Should().Be("20%");
    }

    [Fact]
    public void PlayerBlock_EndedFillsProgressAndIgnoresLatePositionEvents()
    {
        FakeMediaPlayer player = Player();
        using var host = new HeadlessTestHost(new VideoViewPlayer
        {
            Content = Content(),
            Settings = Settings(),
            Player = player,
        });
        player.Advance(TimeSpan.FromSeconds(150));
        player.SetState(MediaState.Ended);
        host.Frame();
        player.Advance(TimeSpan.FromSeconds(-0.5));
        host.Frame();

        Element fill = host.FindByClass("lf-scrub__fill")!;
        Element track = host.FindByClass("lf-scrub__track")!;
        ((double)fill.GetBoundingRect().Width / track.GetBoundingRect().Width).Should().BeApproximately(1.0, 0.01);
        host.FindByClass("lf-time__now")!.TextContent.Should().Be("03:20");
        host.Find("scrub")!.GetAttribute("aria-valuetext").Should().StartWith("03:20");

        player.Initialize(TimeSpan.FromSeconds(200), TimeSpan.Zero, MediaState.Playing, 0.7f);
        host.Frame();
        host.FindByClass("lf-time__now")!.TextContent.Should().Be("00:00");
    }

    [Fact]
    public void DanmakuView_InsertsEmojiAtCaretAndValidatesBeforeSending()
    {
        var controller = new DanmakuController(new DanmakuOptions { MaxLength = 8, InitialCount = 0 });
        using var host = new HeadlessTestHost(new DanmakuView { Controller = controller });

        var input = (InputElement)host.Find("dmInput")!;
        input.Focus();
        host.Frame();
        host.Window.TypeText("hello");
        host.Frame();
        ((InputElement)host.Find("dmInput")!).Value.Should().Be("hello");

        host.Click(host.FindByClass("dm-emoji")!);
        host.Frame(2);
        InputElement afterEmoji = (InputElement)host.Find("dmInput")!;
        afterEmoji.Value.Should().Be("hello 🌊");
        host.Host.Root.FocusManager.FocusedElement?.Id.Should().Be("dmInput");

        host.Window.TypeKey(PhysicalKey.Enter, KeyModifiers.None);
        host.Frame();
        controller.DanmakuCount.Should().Be(1);
        controller.Items.Should().ContainSingle(item => item.Text == "hello 🌊" && item.IsOwn);

        InputElement afterSubmit = (InputElement)host.Find("dmInput")!;
        afterSubmit.Focus();
        host.Window.TypeText("123456789");
        host.Frame();
        host.Window.TypeKey(PhysicalKey.Enter, KeyModifiers.None);
        host.Frame();
        controller.DanmakuCount.Should().Be(1);
        controller.ErrorMessage.Should().Contain("最多 8 个字");
        host.FindByClass("dm-hint__message")!.TextContent.Should().Contain("最多 8 个字");
    }

    [Fact]
    public void ComposedView_SwitchesDeckToDanmakuBarAndKeepsPlaybackClickSemantics()
    {
        FakeMediaPlayer player = Player();
        var controller = new DanmakuController(new DanmakuOptions { InitialCount = 0 });
        using var host = new HeadlessTestHost(new VideoViewPlayer
        {
            Content = Content(),
            Settings = Settings(),
            Player = player,
            Danmaku = controller,
        });

        host.Find("dmBar").Should().BeNull();
        host.Click(host.Find("danmakuBtn")!);
        host.Frame();
        host.Find("dmBar").Should().NotBeNull();
        host.Host.Root.FocusManager.FocusedElement?.Id.Should().Be("dmInput");

        host.Click(host.Find("dmSettingsBtn")!);
        host.Frame();
        host.Find("dmSettings")!.GetAttribute("data-open").Should().Be("true");
        host.Window.TypeKey(PhysicalKey.Escape, KeyModifiers.None);
        host.Frame();
        host.Find("dmSettings")!.GetAttribute("data-open").Should().Be("false");
        host.Find("dmBar").Should().NotBeNull();
        host.Host.Root.FocusManager.FocusedElement?.Id.Should().Be("dmSettingsBtn");

        host.Window.TypeKey(PhysicalKey.Escape, KeyModifiers.None);
        host.Frame();
        host.Find("dmBar").Should().BeNull();

        host.Click(host.Find("danmakuBtn")!);
        host.Frame();
        Element stage = host.Find("stage")!;
        host.ClickPoint(HeadlessTestHost.Ratio(stage, 0.5f, 0.2f));
        host.Frame();
        host.Find("dmBar").Should().BeNull();
        host.Find("player")!.GetAttribute("data-playing").Should().Be("true");

        host.ClickPoint(HeadlessTestHost.Ratio(stage, 0.5f, 0.2f));
        host.Frame();
        host.Find("player")!.GetAttribute("data-playing").Should().Be("false");
        player.State.Should().Be(MediaState.Paused);
        host.Find("dmLayer")!.GetAttribute("data-paused").Should().Be("true");
    }

    [Fact]
    public void PlayerBlock_AutoHidesChromeAfterDesktopIdleAndWakesOnClick()
    {
        FakeMediaPlayer player = Player();
        using var host = new HeadlessTestHost(new VideoViewPlayer
        {
            Content = Content(),
            Settings = Settings(),
            Player = player,
        });
        Element root = host.Find("player")!;
        Element stage = host.Find("stage")!;

        root.HasClass("is-chrome-hidden").Should().BeFalse();
        host.Frame(12);
        root.HasClass("is-chrome-hidden").Should().BeTrue();

        host.ClickPoint(HeadlessTestHost.Ratio(stage, 0.5f, 0.2f));
        root.HasClass("is-chrome-hidden").Should().BeFalse();
        player.State.Should().Be(MediaState.Playing);
        player.Commands.Should().NotContain("pause");

        host.Frame(12);
        root.HasClass("is-chrome-hidden").Should().BeTrue();
        player.SetState(MediaState.Paused);
        host.Frame();
        root.HasClass("is-chrome-hidden").Should().BeFalse();
        host.Frame(20);
        root.HasClass("is-chrome-hidden").Should().BeFalse();
    }

    [Fact]
    public void PlayerBlock_TouchModeUsesThreeSecondDelayAndTapTogglesChrome()
    {
        FakeMediaPlayer player = Player();
        using var host = new HeadlessTestHost(
            new VideoViewPlayer
            {
                Content = Content(),
                Settings = Settings(),
                Player = player,
            },
            coarsePointer: true);
        Element root = host.Find("player")!;
        Element stage = host.Find("stage")!;

        root.HasClass("is-touch").Should().BeTrue();
        host.Frame(12);
        root.HasClass("is-chrome-hidden").Should().BeFalse();
        host.Frame(4);
        root.HasClass("is-chrome-hidden").Should().BeTrue();

        host.ClickPoint(HeadlessTestHost.Ratio(stage, 0.5f, 0.2f));
        root.HasClass("is-chrome-hidden").Should().BeFalse();
        player.State.Should().Be(MediaState.Playing);

        host.ClickPoint(HeadlessTestHost.Ratio(stage, 0.5f, 0.2f));
        root.HasClass("is-chrome-hidden").Should().BeTrue();
        player.State.Should().Be(MediaState.Playing);
        player.Commands.Should().NotContain("pause");
    }

    [Fact]
    public void PlayerBlock_AutoHideCanBeDisabledAndOpenTrayKeepsChromeVisible()
    {
        FakeMediaPlayer player = Player();
        using (var host = new HeadlessTestHost(new VideoViewPlayer
        {
            Content = Content(),
            Settings = Settings(),
            Player = player,
            AutoHideChrome = false,
        }))
        {
            host.Frame(20);
            host.Find("player")!.HasClass("is-chrome-hidden").Should().BeFalse();
        }

        using (var host = new HeadlessTestHost(new VideoViewPlayer
        {
            Content = Content(),
            Settings = Settings(),
            Player = player,
        }))
        {
            Element root = host.Find("player")!;
            host.Click(host.Find("moreBtn")!);
            host.Frame();
            host.Find("tray")!.GetAttribute("data-open").Should().Be("true");
            host.Frame(20);
            root.HasClass("is-chrome-hidden").Should().BeFalse();

            host.Click(host.Find("moreBtn")!);
            host.Frame();
            host.Frame(12);
            root.HasClass("is-chrome-hidden").Should().BeTrue();
        }
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        while (!condition())
        {
            if (stopwatch.Elapsed > TimeSpan.FromSeconds(5))
                throw new TimeoutException("Condition was not reached within five seconds.");
            await Task.Delay(10, TestContext.Current.CancellationToken);
        }
    }
}
