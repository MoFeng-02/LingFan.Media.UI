using AwAUI.UI;
using LingFan.Media.Abstractions;

namespace LingFan.Media.UI.AwAUI.Tests;

public sealed class PlayerControllerTests
{
    private static PlayerContent SampleContent() => new()
    {
        SeriesTitle = "Series",
        Episodes =
        [
            new("01", "First", "One"),
            new("02", "Second", "Two"),
        ],
        Chapters =
        [
            new(0, "Start"),
            new(0.5, "Middle"),
        ],
    };

    private static PlayerSettings SampleSettings() => new()
    {
        InitialEpisodeIndex = 5,
        SpeedSteps = [1, 1.5],
        QualityOptions = ["Q1", "Q2"],
        AspectOptions = ["A1"],
    };

    [Fact]
    public void Configure_ClampsInitialEpisodeAndCopiesInjectedOptions()
    {
        var controller = new PlayerController();
        controller.Configure(SampleContent(), SampleSettings());

        controller.HasEpisodes.Should().BeTrue();
        controller.EpisodeIndex.Value.Should().Be(1);
        controller.Episode.Title.Should().Be("Second");
        controller.SpeedSteps.Should().Equal(1, 1.5);
        controller.QualityOptions.Should().Equal("Q1", "Q2");
        controller.AspectOptions.Should().Equal("A1");
        controller.Duration.Value.Should().Be(0);
        controller.PlaybackState.Value.Should().Be(MediaState.Idle);
        controller.IsPlaying.Value.Should().BeFalse();
    }

    [Fact]
    public void Configure_WithoutContent_LeavesControllerWithoutEpisodes()
    {
        var controller = new PlayerController();
        controller.Configure(null, null);

        controller.HasEpisodes.Should().BeFalse();
        controller.Episode.Title.Should().BeEmpty();
        controller.QualityOptions.Should().BeEmpty();
        controller.AspectOptions.Should().BeEmpty();
    }

    [Fact]
    public void PositionDurationAndBuffer_ProduceClampedRatios()
    {
        var controller = new PlayerController();
        controller.Configure(SampleContent(), null);
        controller.SetDurationSeconds(100);
        controller.SetPositionSeconds(25);
        controller.SetBufferedSeconds(30);

        controller.ProgressRatio.Should().Be(0.25);
        controller.BufferRatio.Should().Be(0.55);

        controller.SetBufferedSeconds(500);
        controller.BufferRatio.Should().Be(1);

        controller.SetPositionSeconds(200);
        controller.Position.Value.Should().Be(100);

        controller.SetDurationSeconds(40);
        controller.Position.Value.Should().Be(40);
    }

    [Fact]
    public void PlaybackState_OnlyPlayingMarksPlaying()
    {
        var controller = new PlayerController();
        controller.SetPlaybackState(MediaState.Buffering);
        controller.IsPlaying.Value.Should().BeFalse();
        controller.SetPlaybackState(MediaState.Playing);
        controller.IsPlaying.Value.Should().BeTrue();
        controller.SetPlaybackState(MediaState.Ended);
        controller.IsPlaying.Value.Should().BeFalse();
    }

    [Fact]
    public void QualityAndAspectCycling_WrapsWithinInjectedOptions()
    {
        var controller = new PlayerController();
        controller.Configure(SampleContent(), SampleSettings());

        controller.QualityLabel.Should().Be("Q1");
        controller.CycleQuality();
        controller.QualityLabel.Should().Be("Q2");
        controller.CycleQuality();
        controller.QualityLabel.Should().Be("Q1");

        controller.AspectLabel.Should().Be("A1");
        controller.CycleAspect();
        controller.AspectLabel.Should().Be("A1");
    }

    [Fact]
    public void SpeedCycle_WrapsWithinInjectedSteps()
    {
        var controller = new PlayerController();
        controller.Configure(SampleContent(), SampleSettings());

        controller.Speed.Value.Should().Be(1);
        controller.CycleSpeed();
        controller.Speed.Value.Should().Be(1.5);
        controller.CycleSpeed();
        controller.Speed.Value.Should().Be(1);
    }

    [Fact]
    public void VolumeState_RemembersRestoreVolumeAndMuteFlag()
    {
        var controller = new PlayerController();
        controller.ApplyVolume(0.72f, false);
        controller.Volume.Value.Should().BeApproximately(0.72, 0.001);
        controller.Muted.Should().BeFalse();

        controller.SetVolumeState(0, true);
        controller.Muted.Should().BeTrue();
        controller.RestoreVolume.Should().BeApproximately(0.72, 0.001);

        controller.ApplyVolume(0.4f, false);
        controller.Volume.Value.Should().BeApproximately(0.4, 0.001);
        controller.IsMuted.Value.Should().BeFalse();
    }

    [Fact]
    public void EpisodeNavigation_RespectsBoundsAndShowsToast()
    {
        var controller = new PlayerController();
        controller.Configure(SampleContent(), null);
        controller.AttachClock(new ManualUIClock());

        controller.PrevEpisode();
        controller.EpisodeIndex.Value.Should().Be(0);
        controller.NextEpisode();
        controller.EpisodeIndex.Value.Should().Be(1);
        controller.NextEpisode();
        controller.EpisodeIndex.Value.Should().Be(1);
        controller.Toast.Value.Should().Be("第 02 集 · Second");
    }

    [Fact]
    public void Toast_ClearsAfterTimeout()
    {
        var clock = new ManualUIClock();
        var controller = new PlayerController();
        controller.AttachClock(clock);
        controller.ShowToast("hello");

        controller.Toast.Value.Should().Be("hello");
        clock.Advance(TimeSpan.FromMilliseconds(PlayerDefaults.ToastDurationMs - 1));
        controller.Toast.Value.Should().Be("hello");
        clock.Advance(TimeSpan.FromMilliseconds(1));
        controller.Toast.Value.Should().BeNull();
    }
}
