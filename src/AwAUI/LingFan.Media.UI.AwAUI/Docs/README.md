# LingFan.Media.UI.AwAUI

AwAUI integration for LingFan.Media: presents decoded video frames inside an AwAUI `GpuViewport`, either as GPU textures imported through `GpuSurface` or as CPU bitmaps with `PresentSoftwareFallback`.

The package references AwAUI; NuGet restores that dependency together with this package.

## What it provides

- `VideoView` — a reusable AwAUI component that resolves an `IAwAuiVideoRenderer` from DI, owns the `GpuViewport` callbacks and subscribes to `IMediaPlayer.VideoFrameAvailable` for its `Player`. It can be placed in any page like a normal AwAUI node.
- `IAwAuiVideoRenderer` / `IAwAuiVideoStats` — the renderer bridge contract used by the view and optional runtime counters for status text and diagnostics.
- `AddAwAuiVideoRenderer()` — a `MediaBuilder` extension that registers the AwAUI video renderer factory (`IVideoRendererFactory`). On Windows it selects the D3D11 hardware-frame zero-copy renderer with CPU bitmap fallback; on macOS/iOS it selects the Metal → IOSurface zero-copy renderer with CPU bitmap fallback; on Android it selects the MediaCodec AHardwareBuffer → AwAUI GLES zero-copy renderer with CPU bitmap fallback; on Linux it selects the VAAPI → Vulkan shared-surface zero-copy renderer with CPU bitmap fallback; on other platforms it selects the cross-platform CPU `AwAuiVideoPresenter`.
- `AwAuiVideoPresenter` / `Nv12FrameConverter` — the cross-platform software-only renderer (NV12 to AwAUI `Bitmap`) used by `VideoView` on non-Windows platforms, and directly by hosts that forward frames themselves (for example HarmonyOS).

CPU frame conversion follows the frame's color information: `SoftwareFrameResource.ColorInfo` wins, otherwise the outer `VideoFrame.ColorInfo` is used; when neither specifies a standard or range, conversion uses BT.601 Full. Explicit BT.601 / BT.709 / BT.2020 and Full / Limited values use their standard matrices, and subsampled chroma is upsampled bilinearly. The software fallback converts BGRA32, RGBA32, RGB24, NV12, NV21, YUV420P, YUV422P and YUV444P; planar YUV sources with a padded row stride are rejected. `Nv12FrameConverter` converts NV12 frames with the same rules.

## Player block and danmaku controls

The package also ships content-agnostic player UI controls. They contain no built-in episodes, poster, danmaku items or playback clock; the host injects content and binds real media services:

- `VideoViewPlayer` — the composite player block (stage, title area, progress rail, transport, option tray and optional danmaku overlay/bar). It fills its container. `Player` (`IMediaPlayer`) supplies position, duration, state, volume, mute and playback rate through properties/events and receives play, pause, seek and rate commands. `Buffer` (`IBufferManager`) supplies buffered duration through `BufferProgressChanged`, so the progress rail shows the real buffered range. Volume and mute updates go through `MediaVolumeWriter` in `LingFan.Media.UI.Shared`, which keeps them off the UI thread and coalesces pending writes. `StageFactory` can return a real `VideoView` bound to the same player; otherwise `PlayerContent.Poster` is shown.
- `PlayerContent` / `PlayerSettings` — host-supplied episodes, chapters, series/category/badge text, poster image, speed steps and quality/aspect option labels. No episodes means the player block renders nothing.
- `DanmakuController` / `DanmakuOptions` — danmaku state machine and its injected initial items, count, max length, opacity, size, speed, area and on/off initial state. `DanmakuOptions.InitialItems` is the only source of danmaku entries; submissions use local state until a host replaces `Submit`/send behavior.
- `DanmakuView` / `DanmakuOverlay` — standalone danmaku card (stage + composer dock) and a stage-only overlay. Both consume a `DanmakuController`; `DanmakuOverlay.Paused` freezes animation with the player pause state.

```csharp
var controller = new DanmakuController(new DanmakuOptions
{
    InitialItems = myDanmakuItems,       // supplied by the host
    InitialCount = 128,                  // optional server-side total
    MaxLength = 40,
});

var playerBlock = new VideoViewPlayer
{
    Content = new PlayerContent
    {
        SeriesTitle = "My series",
        Category = "Documentary",
        Badge = "4K",
        Episodes = myEpisodes,           // PlayerEpisode(number, title, description)
        Chapters = myChapters,           // PlayerChapter(at, title)
        Poster = posterSource,
    },
    Settings = new PlayerSettings
    {
        QualityOptions = ["4K", "1080p", "Auto"],
        AspectOptions = ["Fit", "Fill", "Original"],
    },
    Player = player,                     // IMediaPlayer, opened by the host
    Buffer = bufferManager,              // IBufferManager for buffered range
    StageFactory = () => new VideoView(provider, "lf-stage__video") { Player = player },
    Danmaku = controller,                // optional; adds the danmaku button/bar
};
```

All styling is shipped as global CSS scoped to the controls' own `.lf-*` / `.dm-*` classes. Override those rules or the semantic CSS variables (`--coral`, `--sea`, `--ink-950`, ...) in a host stylesheet to theme the controls.

### Auto-hiding chrome

`VideoViewPlayer` hides its chrome (top info, title/description, progress/controls, resume button, toasts, and overlays) with fade/slide transitions after an idle period while playing. The media plane stays visible and fills the player. Defaults:

- fine pointer: `2 s`; coarse/touch primary pointer: `3 s`. Override with `AutoHideDelay=TimeSpan.FromSeconds(...)` or turn the behavior off with `AutoHideChrome=false`.
- Pointer movement/click/wheel/key input brings the chrome back. Clicking or tapping a hidden stage only wakes the controls; it does not toggle playback.
- In touch mode a tap on a visible playing stage hides the chrome immediately; common play/pause button semantics remain on the transport controls.
- The countdown does not hide chrome while paused/buffering/ended, while the tray or danmaku bar/settings are open, or while an editable field has focus. Closing those resumes the countdown.
- `KeepDanmakuWhenIdle=true` keeps the danmaku layer visible while the rest of the chrome hides.

### Localization

All built-in UI text (labels, tooltips, accessibility names, formatted episode/chapter/volume text, validation errors and toasts) is read from a `PlayerLocalization` instance. The default instance is Simplified Chinese; derive from `PlayerLocalization` and override the virtual members for another language, then assign it before mounting:

```csharp
sealed class EnglishLocalization : PlayerLocalization
{
    public override string Play => "Play";
    public override string Pause => "Pause";
    public override string DanmakuHeading => "Comments";
}

var localization = new EnglishLocalization();
var controller = new DanmakuController(new DanmakuOptions { InitialItems = myDanmakuItems })
{
    Localization = localization,
};
var playerBlock = new VideoViewPlayer
{
    Content = content,
    Player = player,
    Danmaku = controller,
    Localization = localization,
};
```

`VideoViewPlayer.Localization` covers the player block and `DanmakuController.Localization` covers the standalone danmaku card, composer and settings. Both expose virtual properties and methods rather than a resource manager, so localization stays AOT-safe and does not depend on reflection. Set the instance before mounting; replacing the text table changes subsequent controller messages, and a remount applies it to already-rendered labels.

## How to use it

Configure the media services, then host the view in an AwAUI page:

```csharp
services.AddLingFanMedia()
    .AddFFmpeg(options => options.HardwareAcceleration = true)
    .AddD3D11Renderer()          // Windows shared D3D11 device for hardware frames
    // .AddMetalRenderer()       // macOS / iOS shared Metal device for hardware frames
    // .AddVulkanRenderer()      // Linux shared Vulkan device for hardware frames
    .AddAwAuiVideoRenderer()     // registers the AwAUI channel last so it is selected
    .AddSilentAudioOutput();

var provider = services.BuildServiceProvider();
var player = provider.GetRequiredService<IMediaPlayer>();
await player.OpenAsync(new FileMediaSource(path));

var videoView = new VideoView(provider, "player"); // "player" is an optional CSS class
videoView.Player = player;   // set on the AwAUI UI thread after OpenAsync
await player.PlayAsync();
```

On Android enable hardware zero-copy on the MediaCodec backend (`AddMediaCodec(options => options.EnableHardwareZeroCopy = true)`) before registering the AwAUI renderer. With that switch off the decoder emits software frames and the renderer uses the bitmap fallback.

The internal `GpuViewport` is sized and styled by CSS on the optional class (for example `height`, `border-radius`, `object-fit`). The page only needs to include the `VideoView` instance as a child; it does not wire viewport callbacks or frame events itself.

`VideoView` resolves `IVideoRendererFactory` registrations from the last to the first and attaches the first AwAUI-capable renderer. `AddAwAuiVideoRenderer()` is therefore called after other video renderer factories. On unmount the view unsubscribes from the player and releases its renderer; mounting the same instance again resolves a fresh renderer.

### Platform presentation paths

#### Windows

`AddAwAuiVideoRenderer()` chooses the implementation at runtime with `OperatingSystem.IsWindows()`. On Windows it needs `AddD3D11Renderer()` to provide the shared `IGpuDeviceContext` before the first frame is presented.

- **Hardware frames** (`IGpuTextureResource`, NV12/P010) are converted to BGRA on the shared D3D11 device with `ID3D11VideoProcessor::VideoProcessorBlt`, exported as a DXGI shared NT handle, imported by AwAUI (`GpuInteropFeature.ImportTexture`) and published with `GpuSurface.Present`. The CPU readback counter stays at zero on this path.
- **Software frames** (`SoftwareFrameResource`: NV12, YUV420P, BGRA32, RGBA32) are converted to an AwAUI `Bitmap` and published with `GpuSurface.PresentSoftwareFallback`.
- **Fallbacks**: when AwAUI uses its software rasterizer (`Interop == null`), when GPU interop capabilities are missing, or when a hardware frame cannot be exported, the renderer reads the frame back with `IGpuTextureResource.ReadbackToCpu` and publishes it as a bitmap. The counters expose each path separately.
- **Platforms without a platform renderer** (for example HarmonyOS or a custom host): the registered `AwAuiVideoPresenter` accepts NV12 `SoftwareFrameResource` frames, converts them on the CPU and publishes them as AwAUI bitmaps. It provides the same `IAwAuiVideoRenderer` callbacks, so `VideoView` wiring is identical.

#### macOS and iOS

`AddAwAuiVideoRenderer()` also selects the Apple renderer at runtime when `OperatingSystem.IsMacOS()` or `OperatingSystem.IsIOS()`. Call `AddMetalRenderer()` with the Apple backend first; it registers the shared `IGpuDeviceContext` and the `IGpuFrameProducer` used by the VideoToolbox decoder.

- **Hardware frames** (`MetalIOSurfaceTextureResource`, NV12 or BGRA32) are drawn by a Metal shader into a fresh BGRA8 IOSurface on the GPU, then imported by AwAUI with `GpuInteropFeature.ImportTexture` (`ExternalGpuHandleKind.IOSurface`) and published with `GpuSurface.Present`. Each IOSurface is waited to command completion before handoff; `CpuReadbackFrames` stays at zero on this path.
- **Software frames** (`SoftwareFrameResource`) take the same CPU bitmap conversion as Windows and are published with `GpuSurface.PresentSoftwareFallback`.
- **Fallbacks**: with AwAUI's software rasterizer (`Interop == null`), without a Metal device context, or when the IOSurface export or import fails, hardware frames are read back with `IGpuTextureResource.ReadbackToCpu` and published as bitmaps.
- **Other platforms** (hosts without a platform renderer) still use `AwAuiVideoPresenter`, which accepts NV12 `SoftwareFrameResource` frames and publishes CPU bitmaps with the same `IAwAuiVideoRenderer` callbacks.

#### Android

`AddAwAuiVideoRenderer()` selects the Android renderer at runtime when `OperatingSystem.IsAndroid()`. Enable MediaCodec zero-copy on the decoding backend first (`EnableHardwareZeroCopy`); otherwise the decoder delivers software frames and only the bitmap path runs.

- **Hardware frames** (`AndroidHardwareBufferFrameResource`, RGBA32) are produced by the MediaCodec GLES/EGL bridge. The renderer takes a lifetime reference with `TryRetain`, imports the AHB on the UI thread with `GpuInteropFeature.ImportTexture(ExternalGpuHandleKind.HardwareBuffer)`, and publishes it with `GpuSurface.Present` and `ExternalGpuSyncKind.ImplicitSameQueue`. The bridge completes the GPU write before handoff, so no pixel copy or CPU readback occurs.
- **Software frames** (`SoftwareFrameResource`: NV12, YUV420P, BGRA32, RGBA32) use the same CPU bitmap conversion as Windows and Apple and are published with `GpuSurface.PresentSoftwareFallback`.
- **Requirements and limits**: AwAUI's GLES interop must report `ExternalGpuHandleKind.HardwareBuffer` (EGL_ANDROID_image_native_buffer) — use AwAUI's GPU backend. The AwAUI render backend must also keep `GpuInteropFeature` usable when the window surface is restored; a build whose `GpuRenderBackend.InvalidateDeviceResources` permanently invalidates GPU interop drops every hardware frame after the first surface restore. Hardware AHB frames have no CPU readback path: when AwAUI runs on its software rasterizer (`Interop == null`) or the import fails, those frames are dropped and counted in `ImportFailures`. For a CPU-only AwAUI backend, configure software decoding instead of `EnableHardwareZeroCopy`.

#### Linux

`AddAwAuiVideoRenderer()` selects the Linux renderer at runtime when `OperatingSystem.IsLinux()`. Call `AddVulkanRenderer()` for the shared Vulkan device and frame producer, register VAAPI with `AddVaApi()`, and use AwAUI's Vulkan GPU backend (`AWAUI_RENDERER=vulkan`; Linux defaults to OpenGL ES).

- **Hardware frames** (`VulkanImageResource` produced by FFmpeg VAAPI through the Vulkan producer) are copied in GPU memory into one of three alternating RGBA shared-surface slots exported as Vulkan Opaque file descriptors. The source runs without external semaphores (`SharedGpuSyncMode.None`); the UI thread imports each slot once per surface version (`GpuInteropFeature.ImportTexture` with `ExternalGpuHandleKind.VulkanOpaqueFd`) and publishes it with `GpuSurface.Present` using `ExternalGpuSyncKind.ImplicitSameQueue`. No CPU readback is performed; `CpuReadbackFrames` stays zero.
- **Software frames** (`SoftwareFrameResource`: NV12, YUV420P, BGRA32, RGBA32) use the same CPU bitmap conversion as the other platforms and are published with `GpuSurface.PresentSoftwareFallback`.
- **Sync and redraws**: the pipeline producer waits on a renderer gate before writing each frame. On the first UI draw that samples the new frame, the renderer waits for the AwAUI Vulkan device to finish (`vkDeviceWaitIdle`) before releasing the gate, then replaces the surface frame with a callback-free snapshot of the same imported texture. Ordinary UI redraws keep sampling a stable slot while the producer writes the next alternating slot. Slots are only reused after the consumer has finished with them, and imported textures are cached by surface version and handle instead of being recreated per frame.
- **Orientation**: the shared-surface source flips rows when exporting Opaque FD images for Linux consumers; the imported texture is declared with `TopLeftOrigin = false` so AwAUI's compositor restores the upright orientation.
- **Adapter alignment**: AwAUI and LingFan must use the same physical Vulkan device. Both default to discrete GPU, then integrated, virtual, CPU. On hybrid-GPU systems using VAAPI zero-copy, make both select the VAAPI adapter: configure LingFan with `VulkanRendererFactory.PreferredAdapter` (the Linux probe exposes `LINGFAN_VULKAN_ADAPTER`) and constrain the Vulkan loader to that adapter's ICD (for example with `VK_ICD_FILENAMES`) before startup so AwAUI also creates its device there.
- **Requirements and limits**: AwAUI's Vulkan interop must report `ExternalGpuHandleKind.VulkanOpaqueFd` and `ExternalGpuSyncKind.ImplicitSameQueue`. LingFan's Vulkan selector defaults to discrete GPU, then integrated, virtual, CPU; on hybrid-GPU machines using VAAPI zero-copy, align LingFan's `PreferredAdapter` and AwAUI's adapter through the Vulkan loader configuration (for example `VK_ICD_FILENAMES`). When AwAUI runs its software rasterizer (`Interop == null`) hardware Vulkan frames cannot be imported: configure software decoding for a CPU-only AwAUI backend. If the GPU import fails, the frame is dropped and counted in `ImportFailures`.

#### HarmonyOS / OpenHarmony

There is no platform-specific renderer for OpenHarmony: the OpenHarmony backend currently delivers CPU software frames in NV12 and has no GPU zero-copy path, so presentation uses the cross-platform `AwAuiVideoPresenter`. The `Tools/AwAUIProbe` NativeAOT shared library and its ArkTS `XComponent` HAP host show the wiring: `AwAUI.HarmonyOS` and `AwAUI.Rhi.Gles` host a `GpuViewport` whose `Surface` is the presenter's surface, and the player's `VideoFrameAvailable` callback calls `AwAuiVideoPresenter.TryPresent` directly. That probe uses the DevEco/hvigor toolchain rather than the `AwAUITools` hosts and has been run on the x86_64 emulator only.

### Direct frame forwarding

Hosts that own the frame loop can keep using `AwAuiVideoPresenter`:

```csharp
var presenter = new AwAuiVideoPresenter();
var viewport = new GpuViewport { Surface = presenter.Surface };
player.VideoFrameAvailable += frame => presenter.TryPresent(frame);
// Dispose the presenter when the page/player is torn down.
```

Both presenters never take ownership of `VideoFrame` instances. Bitmaps are retained for two published generations before an older one is released, so an in-flight paint never reads freed pixels.

## Design notes

- **Threading.** `IVideoRenderer.Present` runs on the playback pipeline thread and only performs GPU conversion or CPU bitmap preparation. AwAUI `GpuSurface` publishing and texture retirement happen on the UI thread through the viewport render tick.
- **AOT compatible.** No reflection or dynamic code.
- **No airspace.** Presentation happens inside AwAUI's own composition through `GpuViewport`, so UI layers can overlay the video without native child-window clipping.

See the [main README](https://github.com/MoFeng-02/LingFan.Media#readme) for platform validation status.
