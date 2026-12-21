using LingFan.Media.Abstractions;

namespace LingFan.Media.UI.Shared.Tests;

// Binding 测试替身的共享记录：假宿主、假播放器、假工厂与假渲染器把关键动作写进同一份日志，供顺序断言。
internal sealed class BindingTestLog
{
    private readonly List<string> _entries = new();

    public IReadOnlyList<string> Entries => _entries;

    public void Add(string entry) => _entries.Add(entry);

    public void Clear() => _entries.Clear();

    public int IndexOf(string entry) => _entries.IndexOf(entry);

    public int IndexOfStartingWith(string prefix)
    {
        for (int i = 0; i < _entries.Count; i++)
        {
            if (_entries[i].StartsWith(prefix, StringComparison.Ordinal))
                return i;
        }

        return -1;
    }
}

internal sealed class FakeRenderTarget : IRenderTarget
{
    public RenderTargetType Type => RenderTargetType.Custom;

    public RenderHandleType HandleType => RenderHandleType.None;

    public object NativeHandle => this;

    public int Width => 640;

    public int Height => 360;

    public float Scale => 1f;
}
