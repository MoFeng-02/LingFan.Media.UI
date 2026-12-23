using AwAUI.UI;

namespace LingFan.Media.UI.AwAUI.Tests;

public sealed class DanmakuControllerTests
{
    private static DanmakuOptions Options() => new()
    {
        InitialItems =
        [
            new("a", 0, "first"),
            new("b", 1, "second"),
        ],
        InitialCount = 128,
        MaxLength = 8,
        InitialOpacity = 80,
        InitialSize = DanmakuSize.Large,
        InitialSpeed = DanmakuSpeed.Fast,
        InitialArea = DanmakuArea.Top,
        InitiallyOn = true,
    };

    [Fact]
    public void Constructor_AppliesInjectedOptionsAndClampsOpacity()
    {
        var controller = new DanmakuController(Options());

        controller.IsOn.Should().BeTrue();
        controller.DanmakuCount.Should().Be(128);
        controller.Items.Should().HaveCount(2);
        controller.MaxLength.Should().Be(8);
        controller.OpacityPercent.Should().Be(80);
        controller.CurrentSize.Should().Be(DanmakuSize.Large);
        controller.CurrentSpeed.Should().Be(DanmakuSpeed.Fast);
        controller.CurrentArea.Should().Be(DanmakuArea.Top);

        var clamped = new DanmakuController(new DanmakuOptions { InitialOpacity = 1 });
        clamped.OpacityPercent.Should().Be(DanmakuDefaults.MinOpacity);
    }

    [Fact]
    public void Constructor_WithoutItems_StartsEmptyAndZeroCount()
    {
        var controller = new DanmakuController();
        controller.Items.Should().BeEmpty();
        controller.DanmakuCount.Should().Be(0);
        controller.MaxLength.Should().Be(40);
    }

    [Fact]
    public void ToggleOn_FalseDisablesSendingAndClearsError()
    {
        var controller = new DanmakuController(Options());
        controller.SetInput("hello");
        controller.Submit();
        controller.ErrorMessage.Should().BeEmpty();

        controller.ToggleOn();
        controller.IsOn.Should().BeFalse();
        controller.SendDisabled.Should().BeTrue();
        controller.HintMessage.Should().Be("弹幕已关闭，打开开关即可继续");

        controller.SetInput("ignored");
        int before = controller.DanmakuCount;
        controller.Submit();
        controller.DanmakuCount.Should().Be(before);
        controller.ErrorMessage.Should().BeEmpty();
    }

    [Fact]
    public void Submit_EmptyInput_ReportsErrorWithoutSending()
    {
        var controller = new DanmakuController(Options());
        controller.SetInput("   ");
        controller.Submit();

        controller.ErrorMessage.Should().Be("先写点什么，再发送吧");
        controller.DanmakuCount.Should().Be(128);
        controller.Items.Should().HaveCount(2);
        controller.SendDisabled.Should().BeTrue();
    }

    [Fact]
    public void Submit_OverMaxLength_ReportsErrorWithoutSending()
    {
        var controller = new DanmakuController(Options());
        controller.SetInput("123456789");
        controller.Submit();

        controller.ErrorMessage.Should().Contain("最多 8 个字");
        controller.DanmakuCount.Should().Be(128);
        controller.Items.Should().HaveCount(2);
    }

    [Fact]
    public void Submit_ValidText_TrimsAppendsCyclesLaneAndIncrementsCount()
    {
        var controller = new DanmakuController(Options());
        controller.SetInput("  hi  ");
        controller.Submit();

        controller.DanmakuCount.Should().Be(129);
        controller.Items.Should().HaveCount(3);
        DanmakuItem sent = controller.Items[^1];
        sent.Text.Should().Be("hi");
        sent.IsOwn.Should().BeTrue();
        sent.IsFresh.Should().BeTrue();
        sent.Lane.Should().Be(0);
        controller.InputText.Should().BeEmpty();
        controller.ErrorMessage.Should().BeEmpty();
        controller.Toast.Value.Should().Be("已发送到弹幕层");

        controller.SetInput("next");
        controller.Submit();
        controller.Items[^1].Lane.Should().Be(1);
    }

    [Fact]
    public void SubmittedItem_IsRemovedWhenItsDisplayTimeElapses()
    {
        var clock = new ManualUIClock();
        var controller = new DanmakuController(Options());
        controller.Attach(clock);
        controller.SetInput("hello");
        controller.Submit();

        string id = controller.Items[^1].Id;
        double baseDuration = Math.Max(16, 18 + "hello".Length * 0.35);
        int removalMs = (int)Math.Round((baseDuration * DanmakuDefaults.SpeedFactor(DanmakuSpeed.Fast) + 2) * 1000);

        clock.Advance(TimeSpan.FromMilliseconds(removalMs - 1));
        controller.Items.Should().Contain(item => item.Id == id);
        clock.Advance(TimeSpan.FromMilliseconds(1));
        controller.Items.Should().NotContain(item => item.Id == id);
        controller.DanmakuCount.Should().Be(129);
    }

    [Fact]
    public void RemoveItem_CancelsTimerAndDoesNotAffectOtherItems()
    {
        var clock = new ManualUIClock();
        var controller = new DanmakuController(Options());
        controller.Attach(clock);
        controller.SetInput("hi");
        controller.Submit();
        string id = controller.Items[^1].Id;

        controller.RemoveItem(id);
        controller.Items.Should().NotContain(item => item.Id == id);
        controller.Items.Should().Contain(item => item.Id == "a");
        clock.Advance(TimeSpan.FromHours(1));
        controller.Items.Should().Contain(item => item.Id == "a");
    }

    [Fact]
    public void OpacityAndTraySettings_ClampAndShowToast()
    {
        var controller = new DanmakuController(Options());
        controller.SetOpacity(5);
        controller.OpacityPercent.Should().Be(DanmakuDefaults.MinOpacity);
        controller.SetOpacity(999);
        controller.OpacityPercent.Should().Be(DanmakuDefaults.MaxOpacity);

        controller.SetSize(DanmakuSize.Small);
        controller.CurrentSize.Should().Be(DanmakuSize.Small);
        controller.Toast.Value.Should().Be("字号 · 小");
        controller.SetSpeed(DanmakuSpeed.Slow);
        controller.CurrentSpeed.Should().Be(DanmakuSpeed.Slow);
        controller.Toast.Value.Should().Be("速度 · 慢");
        controller.SetArea(DanmakuArea.Full);
        controller.CurrentArea.Should().Be(DanmakuArea.Full);
        controller.Toast.Value.Should().Be("显示区域 · 全屏");
        controller.SetSettingsOpen(true);
        controller.IsSettingsOpen.Should().BeTrue();
        controller.ToggleSettings();
        controller.IsSettingsOpen.Should().BeFalse();
    }
}
