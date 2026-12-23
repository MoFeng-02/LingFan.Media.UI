using AwAUI.UI;
using AwAUI.Threading;
using LingFan.Media.Abstractions;
using LingFan.Media.Sources;
using LingFan.Media.UI.AwAUI;
using Microsoft.Extensions.DependencyInjection;

namespace LingFan.Media.AwAUITools;

/// <summary>播放器控件探针页：用真实 IMediaPlayer 与探针内容夹具驱动播放块 / 弹幕 / 组合视图。</summary>
internal sealed class PlayerKitPage : Component
{
    private readonly ProbeOptions _options;
    private readonly IMediaPlayerFactory _playerFactory;
    private readonly IMediaPlayer _player;
    private readonly IBufferManager? _buffer;
    private readonly VideoView? _videoView;
    private readonly Func<Node>? _stageFactory;
    private readonly PlayerContent _content;
    private readonly PlayerSettings _settings;
    private readonly DanmakuController _danmaku;
    private readonly State<bool> _mediaOpened = new(false);
    private IDispatcher? _dispatcher;

    internal PlayerKitPage(IServiceProvider provider, ProbeOptions options)
    {
        ArgumentNullException.ThrowIfNull(provider);
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _playerFactory = provider.GetRequiredService<IMediaPlayerFactory>();
        _player = _playerFactory.Create();
        _buffer = provider.GetService<IBufferManager>();
        if (options.KitView != "danmaku")
        {
            _videoView = new VideoView(provider, "lf-stage__video") { Player = _player };
            _stageFactory = () => _videoView;
        }

        _content = options.KitAlternate ? ProbePlayerKitContent.Alternate : ProbePlayerKitContent.Sample;
        _settings = options.KitAlternate ? ProbePlayerKitContent.AlternateSettings : ProbePlayerKitContent.SampleSettings;
        IReadOnlyList<DanmakuItem> items = options.KitAlternate ? ProbePlayerKitContent.AlternateDanmaku : ProbePlayerKitContent.SampleDanmaku;
        _danmaku = new DanmakuController(new DanmakuOptions
        {
            InitialItems = items,
            InitialCount = options.KitAlternate ? items.Count : 128,
            MaxLength = options.KitAlternate ? 24 : 40,
        });
    }

    protected override void OnMount()
    {
        base.OnMount();
        _dispatcher = Root?.Host?.Dispatcher;
        if (_options.KitView != "danmaku")
            _ = OpenAndPlayAsync();
    }

    protected override void OnUnmount()
    {
        base.OnUnmount();
        _ = DisposePlayerAsync();
    }

    protected override Node Build()
    {
        Node view = _options.KitView switch
        {
            "danmaku" => new DanmakuView { Controller = _danmaku, Content = _content },
            "player" => new VideoViewPlayer
            {
                Content = _content,
                Settings = _settings,
                Player = _player,
                Buffer = _buffer,
                StageFactory = _mediaOpened.Value ? _stageFactory : null,
            },
            _ => new VideoViewPlayer
            {
                Content = _content,
                Settings = _settings,
                Player = _player,
                Buffer = _buffer,
                Danmaku = _danmaku,
                StageFactory = _mediaOpened.Value ? _stageFactory : null,
            },
        };

        return new Div
        {
            Style = "width: 100%; height: 100%; box-sizing: border-box; margin: 0; padding: 0; overflow: hidden;"
                + " background: radial-gradient(62% 58% at 10% 4%, rgba(35,95,88,0.28), rgba(0,0,0,0)),"
                + " radial-gradient(48% 56% at 94% 96%, rgba(150,82,55,0.18), rgba(0,0,0,0)),"
                + " linear-gradient(180deg, #06100f 0%, #071211 55%, #050c0b 100%);",
            Children = [view],
        };
    }

    private async Task OpenAndPlayAsync()
    {
        try
        {
            _player.Mode = ProcessingMode.RealTime;
            await _player.OpenAsync(new FileMediaSource(_options.ResolveMediaPath())).ConfigureAwait(false);
            PostToUi(() => _mediaOpened.Value = true);
            await _player.PlayAsync().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[PlayerKitProbe] 打开或播放媒体失败：{ex}");
        }
    }

    private void PostToUi(Action action)
    {
        if (_dispatcher is { } dispatcher && !dispatcher.CheckAccess())
        {
            dispatcher.Post(action);
            return;
        }
        action();
    }

    private async Task DisposePlayerAsync()
    {
        try
        {
            await _player.DisposeAsync().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[PlayerKitProbe] 释放播放器失败：{ex}");
        }
    }
}
