using System.Reflection;
using System.Text;

namespace LingFan.Media.UI.AwAUI;

/// <summary>播放器组件内置样式资源。</summary>
internal static class PlayerKitResources
{
    private const string ResourcePrefix = "LingFan.Media.UI.AwAUI.PlayerKit.";

    private static readonly string[] StyleFiles =
    [
        "tokens.css",
        "player-stage.css",
        "player-controls.css",
        "danmaku.css",
        "composed.css",
        "sliders.css",
        "immersive.css",
    ];

    internal static string StyleSheet { get; } = LoadStyleSheet();

    private static string LoadStyleSheet()
    {
        var builder = new StringBuilder();
        foreach (string file in StyleFiles)
        {
            if (builder.Length > 0)
                builder.Append('\n');
            builder.Append(LoadText("Styles." + file));
        }
        return builder.ToString();
    }

    private static string LoadText(string name)
    {
        Assembly assembly = typeof(PlayerKitResources).Assembly;
        using Stream? stream = assembly.GetManifestResourceStream(ResourcePrefix + name);
        if (stream is null)
            throw new InvalidOperationException($"缺少内置资源：{name}");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }
}
