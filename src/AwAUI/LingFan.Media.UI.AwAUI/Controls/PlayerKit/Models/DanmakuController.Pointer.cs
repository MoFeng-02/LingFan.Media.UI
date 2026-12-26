using AwAUI.Platform;
using AwAUI.UI;

namespace LingFan.Media.UI.AwAUI;

public sealed partial class DanmakuController
{
    private long _opacityPointer = DanmakuDefaults.NoPointerId;

    internal void OnOpacityPointerDown(PointerEvent e)
    {
        if (e.Button != PointerButtons.Left || !e.IsPrimary)
            return;
        _opacityPointer = e.PointerId;
        e.CurrentTarget?.SetPointerCapture(e.PointerId);
        SetOpacity(RatioFromPointer(e, e.CurrentTarget) * DanmakuDefaults.MaxOpacity);
        e.PreventDefault();
    }

    internal void OnOpacityPointerMove(PointerEvent e)
    {
        if (_opacityPointer == e.PointerId)
            SetOpacity(RatioFromPointer(e, e.CurrentTarget) * DanmakuDefaults.MaxOpacity);
    }

    internal void OnOpacityPointerUp(PointerEvent e)
    {
        if (_opacityPointer != e.PointerId)
            return;
        _opacityPointer = DanmakuDefaults.NoPointerId;
        if (e.CurrentTarget?.HasPointerCapture(e.PointerId) == true)
            e.CurrentTarget.ReleasePointerCapture(e.PointerId);
    }

    internal void OnOpacityKeyDown(KeyEvent e)
    {
        int current = Opacity.Peek();
        int next;
        switch (e.Key)
        {
            case "ArrowLeft":
            case "ArrowDown":
                next = current - DanmakuDefaults.OpacityKeyStep;
                break;
            case "ArrowRight":
            case "ArrowUp":
                next = current + DanmakuDefaults.OpacityKeyStep;
                break;
            case "PageDown":
                next = current - DanmakuDefaults.OpacityPageStep;
                break;
            case "PageUp":
                next = current + DanmakuDefaults.OpacityPageStep;
                break;
            case "Home":
                next = DanmakuDefaults.MinOpacity;
                break;
            case "End":
                next = DanmakuDefaults.MaxOpacity;
                break;
            default:
                return;
        }
        e.PreventDefault();
        e.StopPropagation();
        SetOpacity(next);
    }

    private static double RatioFromPointer(PointerEvent e, Element? target)
    {
        if (target is null)
            return 0;
        Rect rect = target.GetBoundingRect();
        if (rect.Width <= 0)
            return 0;
        return Math.Clamp((e.Position.X - rect.X) / rect.Width, 0, 1);
    }
}
