# LingFan.Media.UI.Shared

Host-agnostic integration core shared by the LingFan.Media UI hosts. It has no UI framework dependency and no platform-specific code; the host packages reference it transitively.

## What it provides

- `SoftwareFrameConverter` — converts a CPU `SoftwareFrameResource` to 32-bit packed pixels (`BGRA32` or `RGBA32`) in a caller-provided buffer. It does not allocate, scale, rotate, crop or composite, and it never takes ownership of the frame.
- `IFramePixelBuffer` — a row-oriented destination abstraction for hosts that write into a bitmap; hosts that own a contiguous buffer use the `Span<byte>` overload directly.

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
