<p align="center">
  <img src="./logo/LingFan.icon.png" width="120" alt="LingFan.Media.UI" />
</p>

<h1 align="center">LingFan.Media.UI</h1>

<p align="center">
  <strong>LingFan.Media 的 UI 宿主集成 —— Avalonia · AwAUI · .NET MAUI</strong><br />
  <code>net10.0</code> · 可 NativeAOT · GPU 合成优先 · CPU 回退
</p>

<p align="center">
  English: [README.md](./README.md)
</p>

> **状态**：基于 .NET 10 活跃开发，公开 API 与包集合仍可能演进。版本跟随发布标签 `v*`；下面提到的版本以 Releases 为准。

## 这个仓库是什么

**LingFan.Media.UI** 是 [LingFan.Media](https://github.com/MoFeng-02/LingFan.Media) 的配套仓库，只包含 **UI 宿主集成层**——把解码后的帧交给 Avalonia、AwAUI 或 .NET MAUI 控件与平台合成器的可选呈现层。

这里**不包含媒体基础设施**：解封装、解码、时钟、缓冲、帧通道、媒体源、音频输出都在 LingFan.Media 核心，通过 NuGet 包消费。依赖方向严格单向：

```
LingFan.Media.UI.*  →  LingFan.Media.*（核心 NuGet 包）
```

媒体核心不感知任何 UI 框架；本仓每个包都依赖核心，绝不反向。

## 包一览

| 包 | 目标框架 | 提供什么 |
| --- | --- | --- |
| `LingFan.Media.UI.Shared` | `net10.0` | 宿主无关的集成内核：软件帧 CPU 转换（统一像素格式、色域矩阵与双线性色度上采样）、播放器/渲染器绑定协调（回退链、健康拉黑、帧订阅收敛）、播放器音量写入合并与音频分析（FFT 与 PCM 单声道下混）；被各宿主包传递引用 |
| `LingFan.Media.UI.Avalonia` | `net10.0` | Avalonia 的 `VideoView`、配套控件（`MediaControl`、`AudioVisualizer`、进度/音量控件）、Skia CPU 呈现器与 Composition GPU 呈现器 |
| `LingFan.Media.UI.Avalonia.Android` | `net10.0-android` | `UseLingFanMediaAndroidVulkan()`——让 Avalonia 合成器与视频管线共用一个 Android Vulkan 设备 |
| `LingFan.Media.UI.AwAUI` | `net10.0` | AwAUI 的 `VideoView`、渲染桥接与各平台零拷贝呈现（D3D11、Metal、Android AHardwareBuffer → GLES、Vulkan 共享表面）及 CPU 回退，以及不含内置内容、绑定 `IMediaPlayer` 与 `IBufferManager` 的播放器区块（`VideoViewPlayer`）和弹幕控件（`DanmakuView`、`DanmakuOverlay`） |
| `LingFan.Media.UI.Maui` | MAUI 宿主目标（Windows、Android、iOS、Mac Catalyst） | `UseLingFanMediaVideo()` 处理器与平台视频渲染器（Windows 用 Win2D，Android 用 OpenGL ES，iOS / Mac Catalyst 用 Metal） |

每个工程旁的 `Docs/README.md` 就是打包进 NuGet 的包 README，里面有详细的注册与用法示例。例如：

```bash
dotnet add package LingFan.Media.UI.Avalonia
dotnet add package LingFan.Media.UI.Avalonia.Android   # 仅 Android 宿主
dotnet add package LingFan.Media.UI.AwAUI
dotnet add package LingFan.Media.UI.Maui
```

```csharp
using LingFan.Media.UI.Avalonia;

services.AddLingFanMedia()
        .AddFFmpeg()
        .AddAvaloniaControls()
        .AddSkiaPresenter();     // CPU 路径；GPU 合成再串 .AddD3D11Renderer().AddCompositionRenderer()
```

## 开发依赖与发布依赖

媒体核心有两种引用方式，由 MSBuild 属性 **`UseLocalMediaProjects`** 切换：

| 模式 | `UseLocalMediaProjects` | 行为 |
| --- | --- | --- |
| **开发期** | `true` | 所有 UI/探针/测试工程用 `ProjectReference` 指向同级 **`../LingFan.Media` 源码树**，不引用 `LingFan.Media.*` NuGet 包，本地核心改动立刻生效。 |
| **发布期** | `false` | `ProjectReference` 换成 `PackageReference`，依赖 `LingFan.Media.*` 的固定版本（由 **`LingFanMediaVersion`** 单点控制）；这些依赖会写进 `.nuspec`。 |

- **默认**：若 `../LingFan.Media` 存在且包含核心工程，`UseLocalMediaProjects=true`；否则回落为 `false`（走 NuGet 包）。CI 与发布检出没有同级源码，会自动走 NuGet；`.github/workflows/nuget_build.yml` 还会显式传 `-p:UseLocalMediaProjects=false`。
- 显式覆盖：`dotnet build ... -p:UseLocalMediaProjects=false`（或 `true`）。
- 同级源码放在别处：`-p:LingFanMediaRoot=/path/to/LingFan.Media/`。
- 统一升级核心依赖：只改 `Directory.Build.props` 里的 `LingFanMediaVersion`；`Directory.Packages.props` 中所有 `LingFan.Media.*` 的 `PackageVersion` 都用这个属性。
- **打包有闸门**：`UseLocalMediaProjects=true` 时 `dotnet pack` 会直接报错，本地源码模式的工程引用不可能被打进 `.nuspec`。发布打包必须显式传 `-p:UseLocalMediaProjects=false`（发布 workflow 已自动传）。

```powershell
# 开发：引用 ../LingFan.Media 源码（存在时默认如此）
dotnet build LingFan.Media.UI.slnx -c Release

# 发布依赖检查：按固定 NuGet 包 restore / build / pack
dotnet restore nuget.slnx -p:UseLocalMediaProjects=false
dotnet build  nuget.slnx -c Release --no-restore -p:UseLocalMediaProjects=false
dotnet pack   nuget.slnx -c Release --no-build   -p:UseLocalMediaProjects=false
```

## 目录结构

```text
src/
  Shared/LingFan.Media.UI.Shared/              宿主无关的集成内核（软件帧 CPU 转换、播放器/渲染器绑定协调、音量写入合并、音频分析）
  Avalonia/LingFan.Media.UI.Avalonia/          Avalonia 宿主层
  Avalonia/LingFan.Media.UI.Avalonia.Android/  Android Vulkan 引导桥
  AwAUI/LingFan.Media.UI.AwAUI/                AwAUI 宿主层
  Maui/LingFan.Media.UI.Maui/                  .NET MAUI 宿主层
Tools/
  AvaloniaTools/        Avalonia 探针（共享/Desktop/Android/iOS 头）
  AwAUIProbe/           HarmonyOS NEXT 原生探针（ArkTS XComponent + GLES + AwAUI GpuViewport）
  AwAUITools/           AwAUI 探针（Windows/Linux/macOS/Android/iOS 头 + 公共 runner）
  MauiTools/            LingFan.Media.MauiProbe（MAUI 探针）
Test/
  LingFan.Media.UI.Avalonia.Tests/              单元测试（宿主布局映射到核心视口数学）
  LingFan.Media.UI.AwAUI.Tests/                 单元测试（放仓库根目录，不在 src/ 下）
  LingFan.Media.UI.Shared.Tests/                单元测试（宿主无关的帧转换与绑定协调）
LingFan.Media.UI.slnx                           完整解决方案：库 + 探针 + 测试
nuget.slnx                                      发布打包面：仅 5 个 UI 包
Directory.Build.props / Directory.Build.targets / Directory.Packages.props / global.json
Targets/                                        共享注释/质量门禁、AOT 工具链钉版、OpenHarmony AOT 链接
```

`src/` 只放 UI 库；探针与测试都放在仓库根目录，保持生产代码面干净、可分析。

## 构建、测试与打包

前置：.NET SDK **10.0.405** 或更新的 10.0.4xx（见 `global.json`）。平台头需要对应工作负载：`android`（Avalonia.Android 与 Android 工具头）、`maui-windows` / `maui-android`（macOS 上还需 `maui-ios` / `maui-maccatalyst`）；OpenHarmony 探针另需 HarmonyOS NDK。

```powershell
# 单元测试（CI 三平台；枚举全部 Test/*.Tests 工程）
dotnet test --project Test/LingFan.Media.UI.Avalonia.Tests/LingFan.Media.UI.Avalonia.Tests.csproj --no-progress
dotnet test --project Test/LingFan.Media.UI.Shared.Tests/LingFan.Media.UI.Shared.Tests.csproj --no-progress
dotnet test --project Test/LingFan.Media.UI.AwAUI.Tests/LingFan.Media.UI.AwAUI.Tests.csproj --no-progress

# 用本地 LingFan.Media 源码构建全部包（开发默认）
dotnet build nuget.slnx -c Release

# 构建完整解决方案（需要上面的移动端工作负载）
dotnet build LingFan.Media.UI.slnx -c Release
```

CI 工作流：

- `.github/workflows/test.yml` —— 三平台（Ubuntu / Windows / macOS）单元测试，枚举根目录 `Test/*.Tests`。
- `.github/workflows/nuget_build.yml` —— 标签驱动（`v*`）发布：带 `-p:UseLocalMediaProjects=false` 对 `nuget.slnx` 还原/构建/打包，用 NuGet.org OIDC 受信任发布推 nuget.org 与 GitHub Packages，并创建 GitHub Release 挂上全部 `.nupkg`。`workflow_dispatch` 传 `dry_run=true` 只打包；传 `dry_run=false` 会推包但不建 Release。需要仓库 secret `NUGET_USER` 及 nuget.org 上匹配的 Trusted Publishing 策略。

## 探针与样例媒体

`Tools/` 下的探针是验证宿主（不随包发布），用来跑真实 GPU、合成器与设备链路：

- `Tools/AvaloniaTools` —— Desktop / Android / iOS 头；共享应用把 `Resources/Video/sample.mp4` 以 AvaloniaResource 嵌为 `Assets/sample.mp4`，iOS 头打包为 `Video/sample.mp4`。
- `Tools/AwAUITools` —— Windows / Linux / macOS / Android / iOS 头；默认用 `Resources/Video/sample2.mp4`（部分流程还用 `m1.mp4` / `tenbit_test.mp4`）。桌面端接受 `--page playerkit`，用真实媒体打开播放器控件探针。
- `Tools/MauiTools/LingFan.Media.MauiProbe` —— MAUI 探针；把 `Resources/Video/sample.mp4` 放到 `Resources/Video/sample.mp4`（非 Apple 目标）或 `Video/sample.mp4`（Apple bundle）。
- `Tools/AwAUIProbe` —— HarmonyOS NEXT HAP + NativeAOT 库；构建 HAP 前先把 `Resources/Video/m1.mp4` 拷到 `Tools/AwAUIProbe/App/entry/src/main/resources/rawfile/m1.mp4`（详见其 README）。

**样例视频只在本地使用、不入库**：本仓 `.gitignore` 忽略 `Resources/Video/*`。构建/运行引用它们的探针前，请按 [`Resources/Video/README.md`](./Resources/Video/README.md) 列出的文件名放到该目录。

## 命名空间与包命名

自 0.3.1 的命名迁移起，所有 UI 宿主包统一使用 `LingFan.Media.UI.*` 前缀：

| 0.3.1 之前 | 0.3.1 起 |
| --- | --- |
| `LingFan.Media.Avalonia` | `LingFan.Media.UI.Avalonia` |
| `LingFan.Media.Avalonia.Android` | `LingFan.Media.UI.Avalonia.Android` |
| `LingFan.Media.Maui` | `LingFan.Media.UI.Maui` |
| —— | `LingFan.Media.UI.AwAUI`（自首个版本起就用 `UI` 前缀） |

旧包 ID 停在 0.3.0。升级时请更换 PackageReference 并同步 `using` / XAML 命名空间（`using:LingFan.Media.UI.Avalonia`、`clr-namespace:LingFan.Media.UI.Maui;assembly=LingFan.Media.UI.Maui`、`avares://LingFan.Media.UI.Avalonia/...`）。探针工程名（`LingFan.Media.AvaloniaTools*`、`LingFan.Media.MauiProbe`）不是发布包，保持原名。

## 文档与许可

- 媒体核心：[LingFan.Media README](https://github.com/MoFeng-02/LingFan.Media/blob/main/README.zh.md) · [架构总览](https://github.com/MoFeng-02/LingFan.Media/blob/main/docs/zh/guide/architecture.md)
- UI 用法细节：本仓各包的 `Docs/README.md`（`src/Shared/.../Docs/README.md`、`src/Avalonia/.../Docs/README.md`、`src/AwAUI/.../Docs/README.md`、`src/Maui/.../Docs/README.md`）

自有代码基于 **Apache License 2.0** 授权——见 [LICENSE](./LICENSE)。第三方组件及其义务（Avalonia、.NET MAUI、AwAUI、Microsoft.Extensions.* 等）列在 [THIRD_PARTY_NOTICES.zh.md](./THIRD_PARTY_NOTICES.zh.md)（英文：[THIRD_PARTY_NOTICES.md](./THIRD_PARTY_NOTICES.md)）。
