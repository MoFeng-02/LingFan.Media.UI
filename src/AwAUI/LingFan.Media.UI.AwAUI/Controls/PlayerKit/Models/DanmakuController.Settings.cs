namespace LingFan.Media.UI.AwAUI;

public sealed partial class DanmakuController
{
    /// <summary>切换弹幕开关，并清除上一次输入错误。</summary>
    public void ToggleOn() => SetOn(!On.Peek());

    /// <summary>设置弹幕开关。</summary>
    /// <param name="on">是否开启。</param>
    public void SetOn(bool on)
    {
        On.Value = on;
        Error.Value = string.Empty;
        ShowToast(on ? Localization.DanmakuEnabledToast : Localization.DanmakuDisabledToast);
    }

    /// <summary>展开或收起设置面板。</summary>
    public void ToggleSettings() => SetSettingsOpen(!SettingsOpen.Peek());

    /// <summary>设置设置面板是否展开。</summary>
    /// <param name="open">是否展开。</param>
    public void SetSettingsOpen(bool open) => SettingsOpen.Value = open;

    /// <summary>设置弹幕层不透明度；超出 40 到 100 时夹取并四舍五入。</summary>
    /// <param name="percent">不透明度百分比。</param>
    public void SetOpacity(double percent) =>
        Opacity.Value = Math.Clamp((int)Math.Round(percent), DanmakuDefaults.MinOpacity, DanmakuDefaults.MaxOpacity);

    /// <summary>设置字号档位并提示结果。</summary>
    /// <param name="size">字号档位。</param>
    public void SetSize(DanmakuSize size)
    {
        Size.Value = size;
        ShowToast(Localization.DanmakuSizeToast(size));
    }

    /// <summary>设置速度档位并提示结果。</summary>
    /// <param name="speed">速度档位。</param>
    public void SetSpeed(DanmakuSpeed speed)
    {
        Speed.Value = speed;
        ShowToast(Localization.DanmakuSpeedToast(speed));
    }

    /// <summary>设置显示区域并提示结果。</summary>
    /// <param name="area">显示区域。</param>
    public void SetArea(DanmakuArea area)
    {
        Area.Value = area;
        ShowToast(Localization.DanmakuAreaToast(area));
    }

}
