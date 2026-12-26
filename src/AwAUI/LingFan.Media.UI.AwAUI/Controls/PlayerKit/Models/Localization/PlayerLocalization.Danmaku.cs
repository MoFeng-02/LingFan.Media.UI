using System.Globalization;
using DanmakuAreaType = LingFan.Media.UI.AwAUI.DanmakuArea;
using DanmakuSizeType = LingFan.Media.UI.AwAUI.DanmakuSize;
using DanmakuSpeedType = LingFan.Media.UI.AwAUI.DanmakuSpeed;

namespace LingFan.Media.UI.AwAUI;

public partial class PlayerLocalization
{
    private const string ComponentName = "弹幕组件";

    /// <summary>弹幕区的标题文本。</summary>
    public virtual string DanmakuHeading => "弹幕";

    /// <summary>取消按钮文本。</summary>
    public virtual string DanmakuCancel => "取消";

    /// <summary>取消并返回播放栏按钮的无障碍名称。</summary>
    public virtual string DanmakuCancelAria => "取消并返回播放栏";

    /// <summary>取消按钮的提示文本。</summary>
    public virtual string DanmakuReturnToPlayback => "返回播放栏";

    /// <summary>弹幕开启时的输入占位文本。</summary>
    public virtual string DanmakuPlaceholderOn => "发个友善的弹幕吧";

    /// <summary>弹幕关闭时的输入占位文本。</summary>
    public virtual string DanmakuPlaceholderOff => "弹幕已关闭，打开后再发送";

    /// <summary>弹幕输入框的无障碍名称。</summary>
    public virtual string DanmakuInputAria => "弹幕内容";

    /// <summary>插入到输入框的弹幕表情文本。</summary>
    public virtual string DanmakuEmoji => "🌊";

    /// <summary>表情按钮的无障碍名称与提示。</summary>
    public virtual string DanmakuEmojiAria => "插入海浪表情";

    /// <summary>发送按钮文本。</summary>
    public virtual string DanmakuSend => "发送";

    /// <summary>输入框下方的发送快捷键提示。</summary>
    public virtual string DanmakuEnterSend => "Enter 发送";

    /// <summary>作者弹幕徽标文本。</summary>
    public virtual string DanmakuAuthor => "作者";

    /// <summary>自己发送的弹幕徽标文本。</summary>
    public virtual string DanmakuOwn => "我";

    /// <summary>设置按钮文本。</summary>
    public virtual string DanmakuSettings => "设置";

    /// <summary>展开设置按钮的无障碍名称。</summary>
    public virtual string DanmakuOpenSettings => "展开弹幕设置";

    /// <summary>收起设置按钮的无障碍名称。</summary>
    public virtual string DanmakuCloseSettings => "收起弹幕设置";

    /// <summary>弹幕开关的无障碍名称。</summary>
    public virtual string DanmakuToggleAria => "弹幕开关";

    /// <summary>弹幕开启时的开关文本。</summary>
    public virtual string DanmakuEnabled => "已开启";

    /// <summary>弹幕关闭时的开关文本。</summary>
    public virtual string DanmakuDisabled => "已关闭";

    /// <summary>设置面板中的弹幕开关标签。</summary>
    public virtual string DanmakuShowSetting => "显示弹幕";

    /// <summary>不透明度设置标签与无障碍名称。</summary>
    public virtual string DanmakuOpacity => "不透明度";

    /// <summary>字号设置标题。</summary>
    public virtual string DanmakuSize => "字号";

    /// <summary>速度设置标题。</summary>
    public virtual string DanmakuSpeed => "速度";

    /// <summary>显示区域设置标题。</summary>
    public virtual string DanmakuArea => "显示区域";

    /// <summary>输入区默认提示。</summary>
    public virtual string DanmakuHintDefault => "弹幕会从右向左飘过画面";

    /// <summary>弹幕关闭时的输入提示。</summary>
    public virtual string DanmakuHintDisabled => "弹幕已关闭，打开开关即可继续";

    /// <summary>空输入校验错误。</summary>
    public virtual string DanmakuErrorEmpty => "先写点什么，再发送吧";

    /// <summary>发送成功提示。</summary>
    public virtual string DanmakuSent => "已发送到弹幕层";

    /// <summary>弹幕开启提示。</summary>
    public virtual string DanmakuEnabledToast => "弹幕已开启";

    /// <summary>弹幕关闭提示。</summary>
    public virtual string DanmakuDisabledToast => "弹幕已关闭";

    /// <summary>小号字号标签。</summary>
    public virtual string DanmakuSizeSmall => "小";

    /// <summary>标准字号标签。</summary>
    public virtual string DanmakuSizeStandard => "标准";

    /// <summary>大号字号标签。</summary>
    public virtual string DanmakuSizeLarge => "大";

    /// <summary>慢速档位标签。</summary>
    public virtual string DanmakuSpeedSlow => "慢";

    /// <summary>标准速度档位标签。</summary>
    public virtual string DanmakuSpeedStandard => "标准";

    /// <summary>快速档位标签。</summary>
    public virtual string DanmakuSpeedFast => "快";

    /// <summary>顶部区域标签。</summary>
    public virtual string DanmakuAreaTop => "顶部";

    /// <summary>半屏区域标签。</summary>
    public virtual string DanmakuAreaHalf => "半屏";

    /// <summary>全屏区域标签。</summary>
    public virtual string DanmakuAreaFull => "全屏";

    /// <summary>弹幕组件的无障碍名称。</summary>
    /// <param name="title">系列标题，可为空。</param>
    /// <returns>包含系列标题的无障碍名称。</returns>
    public virtual string DanmakuComponentAria(string? title) =>
        string.IsNullOrWhiteSpace(title) ? ComponentName : $"{ComponentName}：{title}";

    /// <summary>弹幕数量文本。</summary>
    /// <param name="count">当前弹幕总数。</param>
    /// <returns>用于计数显示的文本。</returns>
    public virtual string DanmakuCount(int count) =>
        string.Create(CultureInfo.InvariantCulture, $"{count} 条弹幕");

    /// <summary>达到输入上限时的提示。</summary>
    /// <param name="maxLength">最大字符数。</param>
    /// <returns>提示文本。</returns>
    public virtual string DanmakuHintMaxLength(int maxLength) =>
        string.Create(CultureInfo.InvariantCulture, $"已经到 {maxLength} 字上限了");

    /// <summary>输入超过上限时的错误。</summary>
    /// <param name="maxLength">最大字符数。</param>
    /// <returns>校验错误文本。</returns>
    public virtual string DanmakuErrorMaxLength(int maxLength) =>
        string.Create(CultureInfo.InvariantCulture, $"最多 {maxLength} 个字，删掉一些再发");

    /// <summary>字号档位的显示标签。</summary>
    /// <param name="size">字号档位。</param>
    /// <returns>字号标签。</returns>
    public virtual string DanmakuSizeLabel(DanmakuSizeType size) => size switch
    {
        DanmakuSizeType.Small => DanmakuSizeSmall,
        DanmakuSizeType.Large => DanmakuSizeLarge,
        _ => DanmakuSizeStandard,
    };

    /// <summary>速度档位的显示标签。</summary>
    /// <param name="speed">速度档位。</param>
    /// <returns>速度标签。</returns>
    public virtual string DanmakuSpeedLabel(DanmakuSpeedType speed) => speed switch
    {
        DanmakuSpeedType.Slow => DanmakuSpeedSlow,
        DanmakuSpeedType.Fast => DanmakuSpeedFast,
        _ => DanmakuSpeedStandard,
    };

    /// <summary>显示区域的显示标签。</summary>
    /// <param name="area">显示区域。</param>
    /// <returns>区域标签。</returns>
    public virtual string DanmakuAreaLabel(DanmakuAreaType area) => area switch
    {
        DanmakuAreaType.Top => DanmakuAreaTop,
        DanmakuAreaType.Full => DanmakuAreaFull,
        _ => DanmakuAreaHalf,
    };

    /// <summary>字号切换提示。</summary>
    /// <param name="size">字号档位。</param>
    /// <returns>用于提示条的字号文本。</returns>
    public virtual string DanmakuSizeToast(DanmakuSize size) => $"{DanmakuSize} · {DanmakuSizeLabel(size)}";

    /// <summary>速度切换提示。</summary>
    /// <param name="speed">速度档位。</param>
    /// <returns>用于提示条的速度文本。</returns>
    public virtual string DanmakuSpeedToast(DanmakuSpeed speed) => $"{DanmakuSpeed} · {DanmakuSpeedLabel(speed)}";

    /// <summary>显示区域切换提示。</summary>
    /// <param name="area">显示区域。</param>
    /// <returns>用于提示条的显示区域文本。</returns>
    public virtual string DanmakuAreaToast(DanmakuArea area) => $"{DanmakuArea} · {DanmakuAreaLabel(area)}";

    /// <summary>按光标位置生成表情插入文本。</summary>
    /// <param name="needsSpace">光标前是否需要补空格。</param>
    /// <returns>实际插入输入框的文本。</returns>
    public virtual string DanmakuEmojiInsertion(bool needsSpace) => needsSpace ? " " + DanmakuEmoji : DanmakuEmoji;
}
