using AwAUI.Imaging;
using AwAUI.UI;

namespace LingFan.Media.AwAUITools;

/// <summary>播放器控件探针的可选自动截图：指定截图目录时延迟截帧并关闭窗口，未指定时保持交互打开。</summary>
internal static class PlayerKitProbeSession
{
    internal static void Begin(ProbeOptions options, Action closeAction)
    {
        if (string.IsNullOrWhiteSpace(options.ShotDirectory) || ProbeRuntime.Host is not { } host)
            return;

        string directory = Path.GetFullPath(options.ShotDirectory);
        Directory.CreateDirectory(directory);
        string name = $"kit-{options.KitView}{(options.KitAlternate ? "-alt" : string.Empty)}.png";
        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(TimeSpan.FromMilliseconds(Math.Min(options.DurationSeconds, 2.0) * 1000)).ConfigureAwait(false);
                await RunOnUiAsync(host, () =>
                {
                    using AwAUI.Graphics.Bitmap? snapshot = host.CaptureSnapshot(1f);
                    if (snapshot is not null)
                        File.WriteAllBytes(Path.Combine(directory, name), PngCodec.Encode(snapshot));
                    closeAction();
                    return true;
                }).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[PlayerKitProbe] 自动截图失败：{ex}");
            }
        });
    }

    private static Task<T> RunOnUiAsync<T>(UIHost host, Func<T> action)
    {
        if (host.Dispatcher is not { } dispatcher || dispatcher.CheckAccess())
            return Task.FromResult(action());
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        dispatcher.Post(() =>
        {
            try
            {
                completion.TrySetResult(action());
            }
            catch (Exception ex)
            {
                completion.TrySetException(ex);
            }
        });
        return completion.Task;
    }
}
