using AwAUI.Desktop;
using AwAUI.Themes.Fluent;
using LingFan.Media.Abstractions;
using LingFan.Media.Backends.FFmpeg;
using LingFan.Media.Backends.MediaFoundation;
using LingFan.Media.Composition;
using LingFan.Media.Consumers;
using LingFan.Media.Extensions;
using LingFan.Media.Outputs.Wasapi;
using LingFan.Media.Renderers.D3D11;
using LingFan.Media.UI.AwAUI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace LingFan.Media.AwAUITools;

/// <summary>
/// AwAUI Windows 演示工具入口：负责装配 FFmpeg 解码、D3D11 共享设备、WASAPI 音频输出、AwAUI 视频渲染器与桌面宿主。
/// </summary>
public static class Program
{
    /// <summary>进程入口。</summary>
    /// <param name="args">命令行参数，见 <see cref="ProbeOptions"/>。</param>
    /// <returns>进程退出码。</returns>
    [STAThread]
    public static int Main(string[] args)
    {
        ProbeOptions options;
        try
        {
            options = ProbeOptions.Parse(args);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[AwAUITools] 参数错误：{ex.Message}");
            return 2;
        }

        using ServiceProvider provider = BuildServices(options).BuildServiceProvider();
        ILoggerFactory loggerFactory = provider.GetRequiredService<ILoggerFactory>();
        IMediaPlayer player = provider.GetRequiredService<IMediaPlayer>();
        var session = new ProbeSession(
            options, player, loggerFactory.CreateLogger<ProbeSession>());
        ILogger hostLogger = loggerFactory.CreateLogger("AwAUI");

        return AwAppBuilder.Create()
            .UseGpuRenderer(options.GpuRenderer)
            .ConfigureHost((host, context) =>
            {
                ProbeRuntime.Host = host;
                ProbeRuntime.RendererName = context.Renderer.Name;
                // 视频视口每帧整幅翻帧，局部光栅化省不下多少；叠加层淡出后其区域会残留旧帧，故固定关闭。
                host.PartialRaster = false;
                hostLogger.LogInformation(
                    "[AWAUI-HOST] renderer={Renderer} capabilities={Capabilities}",
                    context.Renderer.Name, context.Renderer.Capabilities);
                context.Renderer.Degraded += message =>
                {
                    Interlocked.Increment(ref ProbeRuntime.DegradedCount);
                    hostLogger.LogWarning("[AWAUI-DEGRADED] {Message}", message);
                };
            })
            .ConfigureHost(host => host.UseFluentTheme())
            .RunApplication(new ProbeApp(provider, options, session), args);
    }

    private static IServiceCollection BuildServices(ProbeOptions options)
    {
        var services = new ServiceCollection();
        services.AddLogging(builder => builder
            .AddSimpleConsole(console => console.SingleLine = true)
            .SetMinimumLevel(LogLevel.Information));

        MediaBuilder media = services.AddLingFanMedia();
        // 后端按注册顺序参与回退；本机缺少 FFmpeg 原生库时优先注册 Windows 内置的 MediaFoundation，
        // 避免 FFmpeg 的全局视频解码器工厂先于 MediaFoundation 被选中。
        bool hasFFmpegNative = Directory.EnumerateFiles(AppContext.BaseDirectory, "avcodec*.dll").Any();
        if (hasFFmpegNative)
        {
            AddFFmpeg(media, options);
            media.AddMediaFoundation();
        }
        else
        {
            media.AddMediaFoundation();
            AddFFmpeg(media, options);
        }

        // AddD3D11Renderer() 提供共享 D3D11 设备上下文；随后把 AwAUI 视频渲染器工厂注册为
        // 最后一个 IVideoRendererFactory，播放器与 VideoView 都选中这条通道。
        // 帧由管线经 VideoFrameAvailable 交给视图的渲染器，不创建 D3D11 SwapChain。
        media.AddD3D11Renderer();
        media.AddWasapiOutput();
        media.AddAwAuiVideoRenderer();
        return services;
    }

    private static void AddFFmpeg(MediaBuilder media, ProbeOptions options)
    {
        media.AddFFmpeg(ffmpeg =>
        {
            ffmpeg.FFmpegLibraryPath = AppContext.BaseDirectory;
            ffmpeg.LogLevel = 16; // AV_LOG_ERROR：探针只关心错误，避免原生日志刷屏。
            ffmpeg.HardwareAcceleration = options.HardwareAcceleration;
        });
    }
}
