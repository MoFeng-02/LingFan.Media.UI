namespace LingFan.Media.UI.AwAUI;

/// <summary>弹幕字号档位。</summary>
public enum DanmakuSize
{
    /// <summary>小号（14px）。</summary>
    Small,

    /// <summary>标准（16px）。</summary>
    Standard,

    /// <summary>大号（20px）。</summary>
    Large,
}

/// <summary>弹幕飘过速度档位；速度越慢，飘过耗时越长。</summary>
public enum DanmakuSpeed
{
    /// <summary>慢速。</summary>
    Slow,

    /// <summary>标准速度。</summary>
    Standard,

    /// <summary>快速。</summary>
    Fast,
}

/// <summary>弹幕显示区域；决定可见轨道数量。</summary>
public enum DanmakuArea
{
    /// <summary>顶部两条轨道。</summary>
    Top,

    /// <summary>半屏四条轨道。</summary>
    Half,

    /// <summary>全屏五条轨道。</summary>
    Full,
}

/// <summary>一条弹幕的展示数据。</summary>
/// <param name="Id">稳定标识，用作列表键与定时移除的句柄。</param>
/// <param name="Lane">轨道序号，从 0 开始。</param>
/// <param name="Text">弹幕正文。</param>
/// <param name="IsAuthor">是否为作者标记弹幕。</param>
/// <param name="IsOwn">是否为当前用户发送的弹幕。</param>
/// <param name="DelaySeconds">窄屏首轮动画延迟秒数，负值表示从半途开始。</param>
/// <param name="WideDelaySeconds">宽屏首轮动画延迟秒数；null 表示沿用 <paramref name="DelaySeconds"/>。</param>
/// <param name="BaseDurationSeconds">基础飘过时长秒数，实际时长再乘速度系数。</param>
/// <param name="IsFresh">是否只播放一轮并在结束时移除。</param>
/// <param name="IsStill">是否因减少动态效果而静止显示。</param>
public sealed record DanmakuItem(
    string Id,
    int Lane,
    string Text,
    bool IsAuthor = false,
    bool IsOwn = false,
    double DelaySeconds = 0,
    double? WideDelaySeconds = null,
    double BaseDurationSeconds = DanmakuDefaults.DefaultBaseDurationSeconds,
    bool IsFresh = false,
    bool IsStill = false);
