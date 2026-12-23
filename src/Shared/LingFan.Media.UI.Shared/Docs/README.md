# LingFan.Media.UI.Shared

Host-agnostic integration core shared by the LingFan.Media UI hosts. It has no UI framework dependency and no platform-specific code; the host packages reference it transitively. It provides CPU software frame conversion, the player/renderer binding coordinator used by the video views, coalesced player volume writes, and audio analysis utilities.

## What it provides

- `SoftwareFrameConverter` — converts a CPU `SoftwareFrameResource` to 32-bit packed pixels (`BGRA32` or `RGBA32`) in a caller-provided buffer. It does not allocate, scale, rotate, crop or composite, and it never takes ownership of the frame.
- `IFramePixelBuffer` — a row-oriented destination abstraction for hosts that write into a bitmap; hosts that own a contiguous buffer use the `Span<byte>` overload directly.
- `VideoViewBinder` — owns the binding between a view's `IMediaPlayer` and `IVideoRenderer`: player event subscriptions, loading-state mapping, the renderer fallback chain, renderer health handling and pipeline-thread frame forwarding.
- `IVideoViewBinderHost` — the minimal hooks a view implements: render target, presentation gate, UI-thread dispatch, loading and renderer-change notifications, frame-presented notification and subtitle forwarding.
- `VideoViewBinderOptions` — resolution order, renderer filter, fallback factory and health tracking.
- `MediaVolumeWriter` — coalesces volume and mute targets for one `IMediaPlayer` onto a background serial writer, off the UI thread.
- `Fft` — in-place radix-2 forward FFT and the next-power-of-two helper used to size the transform.
- `PcmDownmix` — decodes interleaved 16-bit integer, 32-bit integer or 32-bit float PCM to mono float samples by averaging the channels.

## Supported formats

| Direction | Formats |
| --- | --- |
| Source | `BGRA32`, `RGBA32`, `RGB24`, `NV12`, `NV21`, `YUV420P`, `YUV422P`, `YUV444P` |
| Destination | `BGRA32`, `RGBA32` |

10-bit formats (`P010`, `YUV420P10`) and any other format are rejected by returning `false`.

## Conversion rules

- **Color**: the effective color information is `source.ColorInfo ?? fallbackColorInfo`. If neither is present, or it specifies neither standard nor range, conversion uses BT.601 Full. A partially specified value falls back to BT.601 for the standard and Full for the range; `Transfer` does not affect the matrix.
- **Chroma upsampling**: subsampled chroma is upsampled bilinearly — 4:2:0 horizontally and vertically, 4:2:2 horizontally only, 4:4:4 is not interpolated. Out-of-range neighbors clamp to the last chroma sample.
- **Layout**: packed sources and NV12/NV21 accept a row stride larger than the tightly packed row (Y and UV rows share the stride for NV12/NV21). Planar `YUV420P` / `YUV422P` / `YUV444P` sources must be tightly packed (`Stride` is `0` or equal to the width); a padded planar stride is rejected.
- **Failure is atomic**: every check, including probing each destination row length, happens before the first write. When the method returns `false`, the destination is untouched. On success, the destination alpha is always 255.
- A `null` source or destination argument throws `ArgumentNullException`.
- Conversion is stateless, synchronous and allocation-free. It is not thread-safe for a shared destination buffer: callers must not write the same destination concurrently.

## Usage

Reference the package (the UI host packages already bring it in transitively):

```bash
dotnet add package LingFan.Media.UI.Shared
```

Convert into a contiguous buffer, such as a pooled BGRA32 staging buffer:

```csharp
using LingFan.Media.Abstractions;
using LingFan.Media.UI.Shared;

byte[] buffer = new byte[softwareFrame.Width * softwareFrame.Height * 4];
bool converted = SoftwareFrameConverter.TryConvert(
    softwareFrame,
    buffer,
    softwareFrame.Width * 4,
    PixelFormat.BGRA32,
    videoFrame.ColorInfo);

if (!converted)
{
    // Unsupported format or layout; the buffer was not modified.
}
```

Convert into a row-oriented destination by implementing `IFramePixelBuffer` for the host bitmap:

```csharp
internal sealed class BitmapPixelBuffer(Bitmap bitmap) : IFramePixelBuffer
{
    public int Width => bitmap.Width;
    public int Height => bitmap.Height;
    public int Stride => bitmap.RowBytes;
    public PixelFormat Format => PixelFormat.RGBA32; // the bitmap stores Rgba8888
    public Span<byte> GetRow(int y) => bitmap.GetRow(y);
}

bool converted = SoftwareFrameConverter.TryConvert(softwareFrame, new BitmapPixelBuffer(bitmap));
```

## Renderer binding

`VideoViewBinder` coordinates the player and renderer lifecycle for a view. The view implements `IVideoViewBinderHost` and configures the binder once:

```csharp
var binder = new VideoViewBinder(
    host: this,
    options: new VideoViewBinderOptions
    {
        ResolutionOrder = RendererResolutionOrder.RegistrationOrder,
        RendererFilter = renderer => renderer is IMyRenderer,          // optional
        IsFallbackFactory = factory => factory is MyFallbackFactory,   // optional
        FallbackFactory = () => new MyFallbackFactory(),               // optional
        TrackHealth = true,
    },
    logger: logger,
    services: services);

binder.SetPlayer(player);
binder.EnsureRenderer();
binder.RefreshFrameSubscription(); // after CanPresent changes
```

- **Resolution**: registered `IVideoRendererFactory` instances are tried in registration order, or in reverse when configured. `IsFallbackFactory` matches are removed from the DI candidates, a `RendererType` preference moves the first matching DI factory to the front (matched by `factory.GetType().Name.Contains(preferred.Name)`), and `FallbackFactory` is always appended last. A candidate rejected by `RendererFilter` is not attached, disposed or blacklisted. A candidate whose `Create` or `Attach` throws is cleaned up with best-effort `Detach` + `Dispose` and the next candidate is tried.
- **Health**: with `TrackHealth`, a renderer implementing `IRendererHealth` is watched. An `Unhealthy` signal is posted through `host.Post`, blacklists the factory type of the current renderer and rebuilds the chain. Events from a renderer that is no longer current are ignored.
- **Player**: `SetPlayer` is idempotent; it unsubscribes the previous player and subscribes the new one. The initial loading state is `player.Session is null` and is reported synchronously. Later `StateChanged` updates are posted through `host.Post`: `Opening` and `Buffering` are loading, every other state is not. Unbinding leaves the loading state unchanged.
- **Frames**: `VideoFrameAvailable` is subscribed only while a player, a renderer and `host.CanPresent` are all present. `PresentFrame` runs on the pipeline thread, forwards the frame to the current renderer and then calls `host.OnFramePresented`; it never disposes the frame. An `ObjectDisposedException` from a renderer is treated as a teardown race and ignored; other renderer exceptions are logged and the frame is dropped.
- **Teardown**: `DetachRenderer` unsubscribes health, calls `Detach`, then `Dispose`, clears the state, notifies the host with `null`, and updates the frame subscription. Exceptions from `Detach` or `Dispose` are logged and do not stop teardown. `Dispose` is idempotent and also unbinds the player.

Threading: every member except `PresentFrame` (and the read-only `Renderer` / `ActiveFactoryType` properties) must be called on the UI thread. `PresentFrame` only reads an atomic renderer snapshot and does not touch subscription state. `IRendererHealth.Unhealthy` may arrive on any thread and is posted through `host.Post`.

## Volume writes

`MediaVolumeWriter` keeps high-frequency volume or mute changes off the UI thread. Some audio outputs (for example WASAPI) wait synchronously for their render thread inside the `Volume` setter, so writing on every slider pointer event can stall rendering. The writer keeps only the newest target and applies it on a background task; it never waits on the caller thread.

```csharp
using LingFan.Media.UI.Shared;

var volume = new MediaVolumeWriter();   // default minimum interval between background writes is 40 ms
volume.WriteFailed += (player, error) =
{
    // Raised on a background thread; marshal to the UI thread before touching UI state.
};
volume.Bind(player);

volume.Set(0.35f, muted: false);        // safe to call for every pointer move
volume.Bind(null);                      // switching or detaching drops pending targets for the old player
```

- **`Bind(player)`** — selects the only player this writer writes to. Switching to another player or `null` discards a queued target for the previous player; an already executing setter is allowed to finish. Calling it with the same player again is a no-op.
- **`Set(volume, muted)`** — clamps `volume` to 0..1, ignores non-finite values by throwing `ArgumentOutOfRangeException`, and does nothing while unbound. The first target starts immediately; later targets replace any queued target and are applied serially, at least `minimumInterval` apart. Only `Volume` or `IsMuted` values that differ from the player's current values are assigned.
- **`HasPendingWrites`** — true while a queued or executing target exists for the currently bound player. Hosts can use it to avoid copying a stale player value back into their controls during a pending write.
- **`WriteFailed`** — reports property-setter exceptions with the affected player. The writer keeps running for later targets; a failed target is not retried automatically.
- **`Dispose`** — unbinds, drops pending targets and makes further `Bind`/`Set` calls throw `ObjectDisposedException`. An in-flight setter still completes.

All public members are thread-safe. The writer has no UI or platform dependency and does not touch seek, playback or rate commands. Construct it with a `minimumInterval` when a different cadence is needed; `TimeSpan.Zero` disables the extra wait between writes.

## Audio analysis

`Fft` and `PcmDownmix` are stateless, synchronous, allocation-free helpers for host visualizers and spectrum displays.

```csharp
using LingFan.Media.Abstractions;
using LingFan.Media.UI.Shared;

// Downmix an interleaved PCM frame to mono float samples (zero the buffer first for silence on unsupported formats).
float[] mono = new float[Math.Max(1, frame.FrameCount)];
PcmDownmix.DecodeToMonoFloat(frame.Data.Span, frame.SampleFormat, frame.Channels, mono);

// Forward FFT: the length must be a positive power of two.
int n = Fft.NextPow2(mono.Length);   // smallest power of two >= length, never below 8
float[] real = new float[n];
float[] imag = new float[n];
mono.AsSpan(0, Math.Min(mono.Length, n)).CopyTo(real);
Fft.Forward(real, imag);             // real and imag are overwritten with the frequency-domain result
```

- **`Fft.Forward(real, imag)`** — in-place Cooley-Tukey radix-2 forward transform. `real` and `imag` must have the same length, which must be a positive power of two; otherwise it throws `ArgumentException` before touching either span. A length of one is a no-op.
- **`Fft.NextPow2(value)`** — returns the smallest power of two greater than or equal to `value`, with a floor of 8. Values up to 2^30 are accepted; larger values throw `ArgumentOutOfRangeException`.
- **`PcmDownmix.DecodeToMonoFloat(pcm, format, channels, destination)`** — supports `SampleFormat.S16` (normalized by 32768), `S32` (normalized by 2147483648) and `F32`; samples are averaged across `channels` (values below 1 are treated as mono). Only complete frames are read and at most `destination.Length` samples are written; trailing partial frames, trailing bytes and destination entries beyond the decoded frames are left untouched. An unsupported format writes nothing.
