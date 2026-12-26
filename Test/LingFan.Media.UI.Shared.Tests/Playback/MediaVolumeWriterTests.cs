using System.Diagnostics;
using LingFan.Media.Abstractions;
using LingFan.Media.UI.Shared;

namespace LingFan.Media.UI.Shared.Tests;

public sealed class MediaVolumeWriterTests
{
    [Fact]
    public async Task Set_CoalescesLatestTargetWithoutBlockingCaller()
    {
        using var gate = new ManualResetEventSlim(false);
        var player = new VolumeWriteProbe { VolumeGate = gate };
        using var writer = new MediaVolumeWriter(TimeSpan.FromMilliseconds(5));
        try
        {
            writer.Bind(player);
            var stopwatch = Stopwatch.StartNew();
            writer.Set(0.1f, false);
            stopwatch.Stop();
            stopwatch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(1));

            await WaitUntilAsync(() => player.VolumeWriteStarted.IsSet);
            for (int step = 2; step <= 9; step++)
                writer.Set(step / 10f, false);

            gate.Set();
            await WaitUntilAsync(() => !writer.HasPendingWrites && player.Volume == 0.9f);

            player.VolumeWrites.Should().Equal(0.1f, 0.9f);
            writer.HasPendingWrites.Should().BeFalse();
        }
        finally
        {
            gate.Set();
        }
    }

    [Fact]
    public async Task Bind_SwitchPlayer_DiscardsPendingTargetForPreviousPlayer()
    {
        using var gate = new ManualResetEventSlim(false);
        var previous = new VolumeWriteProbe { VolumeGate = gate };
        var current = new VolumeWriteProbe();
        using var writer = new MediaVolumeWriter(TimeSpan.FromMilliseconds(5));
        try
        {
            writer.Bind(previous);
            writer.Set(0.2f, false);
            await WaitUntilAsync(() => previous.VolumeWriteStarted.IsSet);
            writer.Set(0.8f, false);

            writer.Bind(current);
            gate.Set();
            await WaitUntilAsync(() => previous.Volume == 0.2f);
            await Task.Delay(30, TestContext.Current.CancellationToken);

            previous.VolumeWrites.Should().Equal(0.2f);
            current.VolumeWrites.Should().BeEmpty();
            writer.Set(0.4f, true);
            await WaitUntilAsync(() => !writer.HasPendingWrites && current.Volume == 0.4f && current.IsMuted);

            previous.VolumeWrites.Should().Equal(0.2f);
            current.VolumeWrites.Should().Equal(0.4f);
        }
        finally
        {
            gate.Set();
        }
    }

    [Fact]
    public async Task Set_WritesOnlyChangedProperties_AndRoundTripsMute()
    {
        var player = new VolumeWriteProbe();
        using var writer = new MediaVolumeWriter(TimeSpan.FromMilliseconds(1));
        writer.Bind(player);

        writer.Set(0.6f, false);
        await WaitUntilAsync(() => !writer.HasPendingWrites && player.Volume == 0.6f);
        writer.Set(0.7f, false);
        await WaitUntilAsync(() => !writer.HasPendingWrites && player.Volume == 0.7f);
        player.IsMutedWrites.Should().Be(0);

        writer.Set(0f, true);
        await WaitUntilAsync(() => !writer.HasPendingWrites && player.Volume == 0f && player.IsMuted);
        writer.Set(0.5f, false);
        await WaitUntilAsync(() => !writer.HasPendingWrites && player.Volume == 0.5f && !player.IsMuted);

        player.VolumeWrites.Should().Equal(0.6f, 0.7f, 0f, 0.5f);
        player.IsMutedWrites.Should().Be(2);
    }

    [Fact]
    public async Task WriteFailure_RaisesEventWithBoundPlayer_AndContinuesWithNextTarget()
    {
        var failure = new InvalidOperationException("volume rejected");
        var player = new VolumeWriteProbe { VolumeFailure = failure, FailureVolume = 0.5f };
        using var writer = new MediaVolumeWriter(TimeSpan.FromMilliseconds(1));
        var reported = new TaskCompletionSource<(IMediaPlayer Player, Exception Error)>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        writer.WriteFailed += (failedPlayer, error) => reported.TrySetResult((failedPlayer, error));
        writer.Bind(player);

        writer.Set(0.5f, false);
        (IMediaPlayer Player, Exception Error) result = await reported.Task.WaitAsync(
            TimeSpan.FromSeconds(2), TestContext.Current.CancellationToken);
        result.Player.Should().BeSameAs(player);
        result.Error.Should().BeSameAs(failure);

        writer.Set(0.7f, false);
        await WaitUntilAsync(() => !writer.HasPendingWrites && player.Volume == 0.7f);
        player.VolumeWrites.Should().Equal(0.7f);
    }

    [Fact]
    public async Task BindNull_DiscardsPendingTarget_AndDisposeRejectsFurtherUse()
    {
        using var gate = new ManualResetEventSlim(false);
        var player = new VolumeWriteProbe { VolumeGate = gate };
        using var writer = new MediaVolumeWriter(TimeSpan.FromMilliseconds(1));
        try
        {
            writer.Bind(player);
            writer.Set(0.2f, false);
            await WaitUntilAsync(() => player.VolumeWriteStarted.IsSet);
            writer.Set(0.8f, false);

            writer.Bind(null);
            gate.Set();
            await WaitUntilAsync(() => player.Volume == 0.2f);
            await Task.Delay(30, TestContext.Current.CancellationToken);
            player.VolumeWrites.Should().Equal(0.2f);

            writer.Dispose();
            Action set = () => writer.Set(0.5f, false);
            Action bind = () => writer.Bind(player);
            set.Should().Throw<ObjectDisposedException>();
            bind.Should().Throw<ObjectDisposedException>();
        }
        finally
        {
            gate.Set();
        }
    }

    [Fact]
    public void Constructor_NegativeInterval_Throws()
    {
        Action create = () => _ = new MediaVolumeWriter(TimeSpan.FromMilliseconds(-1));
        create.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("minimumInterval");
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void Set_NonFiniteVolume_Throws(float invalid)
    {
        using var writer = new MediaVolumeWriter(TimeSpan.Zero);
        Action set = () => writer.Set(invalid, false);
        set.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("volume");
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        var stopwatch = Stopwatch.StartNew();
        while (!condition())
        {
            if (stopwatch.Elapsed > TimeSpan.FromSeconds(5))
                throw new TimeoutException("Condition was not reached within five seconds.");
            await Task.Delay(10, TestContext.Current.CancellationToken);
        }
    }
}
