<p align="center">
  <img src="./logo/LingFan.icon.png" width="120" alt="LingFan.Media.UI" />
</p>

<h1 align="center">LingFan.Media.UI</h1>

<p align="center">
  <strong>UI host integrations for LingFan.Media — Avalonia · AwAUI · .NET MAUI</strong><br />
  <code>net10.0</code> · <code>NativeAOT-ready</code> · GPU composition first · CPU fallback
</p>

<p align="center">
  中文版：[README.zh.md](./README.zh.md)
</p>

> **Status**: active development on .NET 10; public APIs and package set may still evolve. Package versions follow release tags `v*`; the versions below come from the same repository.

## What this repository is

**LingFan.Media.UI** is a companion repository to [LingFan.Media](https://github.com/MoFeng-02/LingFan.Media). It contains only the **UI host integration layers** — the optional presentation layer that hands decoded frames to Avalonia, AwAUI or .NET MAUI controls and platform compositors.

It does **not** contain media infrastructure. Demuxing, decoding, clocks, buffers, the frame channel, media sources and audio outputs stay in LingFan.Media core and are consumed as NuGet packages. The dependency direction is strictly one-way:

```
LingFan.Media.UI.*  →  LingFan.Media.* (core NuGet packages)
```

The media core knows nothing about UI frameworks. Every package here depends on the core, never the reverse.

## Packages

| Package | Target | What it provides |
| --- | --- | --- |
| `LingFan.Media.UI.Shared` | `net10.0` | Host-agnostic integration core: CPU software frame conversion (one pixel-format, color-matrix and bilinear chroma-upsampling implementation), player/renderer binding coordination (fallback chain, health tracking, frame subscription convergence), coalesced player volume writes and audio analysis (FFT and PCM mono downmix); referenced transitively by every host package |
| `LingFan.Media.UI.Avalonia` | `net10.0` | Avalonia `VideoView`, companion controls (`MediaControl`, `AudioVisualizer`, progress/volume controls), Skia CPU presenter and the Composition GPU presenters |
| `LingFan.Media.UI.Avalonia.Android` | `net10.0-android` | `UseLingFanMediaAndroidVulkan()` — an Android Vulkan device shared between the Avalonia compositor and the video pipeline |
| `LingFan.Media.UI.AwAUI` | `net10.0` | AwAUI `VideoView`, renderer bridge and platform zero-copy presenters (D3D11, Metal, Android AHardwareBuffer → GLES, Vulkan shared surface) with CPU fallback; content-agnostic player block (`VideoViewPlayer`) and danmaku controls (`DanmakuView`, `DanmakuOverlay`) bound to `IMediaPlayer` and `IBufferManager` |
| `LingFan.Media.UI.Maui` | MAUI host targets (Windows, Android, iOS, Mac Catalyst) | `UseLingFanMediaVideo()` handler and platform video renderers (Win2D on Windows, OpenGL ES on Android, Metal on iOS / Mac Catalyst) |

Each package's `Docs/README.md` next to its project is packed as the package README and has the detailed registration and usage snippet. For example:

```bash
dotnet add package LingFan.Media.UI.Avalonia
dotnet add package LingFan.Media.UI.Avalonia.Android   # Android hosts only
dotnet add package LingFan.Media.UI.AwAUI
dotnet add package LingFan.Media.UI.Maui
```

```csharp
using LingFan.Media.UI.Avalonia;

services.AddLingFanMedia()
        .AddFFmpeg()
        .AddAvaloniaControls()
        .AddSkiaPresenter();     // CPU path; add .AddD3D11Renderer().AddCompositionRenderer() for GPU composition
```

## Development vs release dependencies

The media core is referenced in one of two modes, selected by the MSBuild property **`UseLocalMediaProjects`**:

| Mode | `UseLocalMediaProjects` | What happens |
| --- | --- | --- |
| **Development** | `true` | Every UI/probe/test project references the sibling **`../LingFan.Media` source tree** with `ProjectReference`. No `LingFan.Media.*` NuGet package is referenced, so local core changes are picked up immediately. |
| **Release** | `false` | `ProjectReference`s are replaced by `PackageReference`s to `LingFan.Media.*` at a fixed version controlled by **`LingFanMediaVersion`**; these become the package dependencies in the `.nuspec`. |

- **Default**: if `../LingFan.Media` exists with its core projects, `UseLocalMediaProjects=true`; otherwise it falls back to `false` (NuGet packages). CI and release checkouts have no sibling source, so they use the NuGet path automatically; `.github/workflows/nuget_build.yml` also passes `-p:UseLocalMediaProjects=false` explicitly.
- Override explicitly: `dotnet build ... -p:UseLocalMediaProjects=false` (or `true`).
- Different sibling checkout location: `-p:LingFanMediaRoot=/path/to/LingFan.Media/`.
- Bump the core dependency for all UI packages in one place: change `LingFanMediaVersion` (currently in `Directory.Build.props`); package versions in `Directory.Packages.props` use the same property.
- **Packing is guarded**: `dotnet pack` fails while `UseLocalMediaProjects=true`, so a local-source build can never produce a package with local `ProjectReference`s in its `.nuspec`. Always pack with `-p:UseLocalMediaProjects=false` (the release workflow does).

```powershell
# Development: references ../LingFan.Media sources (when present)
dotnet build LingFan.Media.UI.slnx -c Release

# Release dependency check: restore/build/pack against pinned NuGet packages
dotnet restore nuget.slnx -p:UseLocalMediaProjects=false
dotnet build  nuget.slnx -c Release --no-restore -p:UseLocalMediaProjects=false
dotnet pack   nuget.slnx -c Release --no-build   -p:UseLocalMediaProjects=false
```

## Repository layout

```text
src/
  Shared/LingFan.Media.UI.Shared/              Host-agnostic integration core (CPU software frame conversion, renderer binding coordination, coalesced volume writes and audio analysis)
  Avalonia/LingFan.Media.UI.Avalonia/          Avalonia host layer
  Avalonia/LingFan.Media.UI.Avalonia.Android/  Android Vulkan bridge
  AwAUI/LingFan.Media.UI.AwAUI/                AwAUI host layer
  Maui/LingFan.Media.UI.Maui/                  .NET MAUI host layer
Tools/
  AvaloniaTools/        Avalonia probes (shared/Desktop/Android/iOS heads)
  AwAUIProbe/           HarmonyOS NEXT native probe (ArkTS XComponent + GLES + AwAUI GpuViewport)
  AwAUITools/           AwAUI probes (Windows/Linux/macOS/Android/iOS heads + runner)
  MauiTools/            LingFan.Media.MauiProbe (MAUI probe)
Test/
  LingFan.Media.UI.Avalonia.Tests/              Unit tests (host layout mapped to the core viewport math)
  LingFan.Media.UI.AwAUI.Tests/                 Unit tests (kept at the repository root, not under src/)
  LingFan.Media.UI.Shared.Tests/                Unit tests (host-agnostic frame conversion and renderer binding)
LingFan.Media.UI.slnx                           Full solution: libraries + probes + tests
nuget.slnx                                      Release packing surface: the 5 UI packages only
Directory.Build.props / Directory.Build.targets / Directory.Packages.props / global.json
Targets/                                        Shared comment/quality gates, AOT toolchain pin, OpenHarmony AOT link
```

`src/` contains only the UI libraries; probes and tests live at the repository root so the production surface stays analyzable.

## Build, test and pack

Prerequisites: .NET SDK **10.0.405** or newer 10.0.4xx (see `global.json`). Platform heads need their workloads: `android` for the Avalonia.Android/tool heads, `maui-windows` / `maui-android` (plus `maui-ios` / `maui-maccatalyst` on macOS), and the OpenHarmony probe needs the HarmonyOS NDK.

```powershell
# Unit tests (3 platforms in CI; enumerate all Test/*.Tests projects)
dotnet test --project Test/LingFan.Media.UI.Avalonia.Tests/LingFan.Media.UI.Avalonia.Tests.csproj --no-progress
dotnet test --project Test/LingFan.Media.UI.Shared.Tests/LingFan.Media.UI.Shared.Tests.csproj --no-progress
dotnet test --project Test/LingFan.Media.UI.AwAUI.Tests/LingFan.Media.UI.AwAUI.Tests.csproj --no-progress

# Build all packages against local LingFan.Media sources (development default)
dotnet build nuget.slnx -c Release

# Build the whole solution (needs the mobile workloads above)
dotnet build LingFan.Media.UI.slnx -c Release
```

CI workflows:

- `.github/workflows/test.yml` — three-platform (Ubuntu / Windows / macOS) unit tests, enumerating `Test/*.Tests`.
- `.github/workflows/nuget_build.yml` — tag-driven (`v*`) release: restore/build/pack `nuget.slnx` with `-p:UseLocalMediaProjects=false`, publish with NuGet.org OIDC trusted publishing to nuget.org and GitHub Packages, and create a GitHub Release with all `.nupkg` assets. `workflow_dispatch` with `dry_run=true` only packs; with `dry_run=false` it publishes packages without creating a Release. It needs the repository secret `NUGET_USER` and a matching trusted-publishing policy on nuget.org.

## Probes and sample media

The probe applications under `Tools/` are verification hosts (not shipped as packages). They exercise real GPU, compositor and device paths:

- `Tools/AvaloniaTools` — Desktop, Android and iOS heads; the shared app embeds `Resources/Video/sample.mp4` as `Assets/sample.mp4` (AvaloniaResource), the iOS head bundles `Video/sample.mp4`.
- `Tools/AwAUITools` — Windows, Linux, macOS, Android and iOS heads; defaults to `Resources/Video/sample2.mp4` (and uses `m1.mp4` / `tenbit_test.mp4` in some flows). Desktop heads accept `--page playerkit` to open the player-kit control probe against real media.
- `Tools/MauiTools/LingFan.Media.MauiProbe` — MAUI probe; stages `Resources/Video/sample.mp4` as `Resources/Video/sample.mp4` (non-Apple targets) or `Video/sample.mp4` (Apple bundles).
- `Tools/AwAUIProbe` — HarmonyOS NEXT HAP + NativeAOT library; copy `Resources/Video/m1.mp4` to `Tools/AwAUIProbe/App/entry/src/main/resources/rawfile/m1.mp4` before building the HAP (see its README).

**Sample videos are local-only and not committed**: `Resources/Video/*` is git-ignored in this repository. Place the files listed in [`Resources/Video/README.md`](./Resources/Video/README.md) there before building/running the probes that reference them.

## Namespace / package naming

All UI host packages use the `LingFan.Media.UI.*` prefix after the 0.3.1 naming migration:

| Before 0.3.1 | 0.3.1 and later |
| --- | --- |
| `LingFan.Media.Avalonia` | `LingFan.Media.UI.Avalonia` |
| `LingFan.Media.Avalonia.Android` | `LingFan.Media.UI.Avalonia.Android` |
| `LingFan.Media.Maui` | `LingFan.Media.UI.Maui` |
| — | `LingFan.Media.UI.AwAUI` (has used the `UI` prefix since its first release) |

The old package IDs stopped at 0.3.0. Replace the PackageReference and update `using` / XAML namespaces (`using:LingFan.Media.UI.Avalonia`, `clr-namespace:LingFan.Media.UI.Maui;assembly=LingFan.Media.UI.Maui`, `avares://LingFan.Media.UI.Avalonia/...`). Probe project names (`LingFan.Media.AvaloniaTools*`, `LingFan.Media.MauiProbe`) are not shipped packages and keep their names.

## Documentation and license

- Media core: [LingFan.Media README](https://github.com/MoFeng-02/LingFan.Media/blob/main/README.md) · [architecture](https://github.com/MoFeng-02/LingFan.Media/blob/main/docs/guide/architecture.md)
- UI usage details: each package's `Docs/README.md` in this repository (`src/Shared/.../Docs/README.md`, `src/Avalonia/.../Docs/README.md`, `src/AwAUI/.../Docs/README.md`, `src/Maui/.../Docs/README.md`)

Own code is licensed under the **Apache License 2.0** — see [LICENSE](./LICENSE). Third-party components and their obligations (Avalonia, .NET MAUI, AwAUI, Microsoft.Extensions.*, etc.) are listed in [THIRD_PARTY_NOTICES.md](./THIRD_PARTY_NOTICES.md) (also in Chinese: [THIRD_PARTY_NOTICES.zh.md](./THIRD_PARTY_NOTICES.zh.md)).
