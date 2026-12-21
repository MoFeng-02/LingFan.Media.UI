# Probe sample media (local only)

The probe projects under `src/Tools/` expect several sample videos at `Resources/Video/`. These files are **not committed** (see the root `.gitignore`: `/Resources/Video/*`); the CI unit-test workflow does not build the probes.

Place the following files in this directory before building the probes that reference them:

| File | Used by |
| --- | --- |
| `sample.mp4` | `AvaloniaTools` (shared app embeds it as `Assets/sample.mp4`; iOS bundles `Video/sample.mp4`), `MauiProbe` (staged as `Resources/Video/sample.mp4` / Apple `Video/sample.mp4`) |
| `sample2.mp4` | `AwAUITools` (default playback file on all heads) |
| `m1.mp4` | `AwAUITools` Linux head output; `AwAUIProbe` (copy to `src/Tools/AwAUIProbe/App/entry/src/main/resources/rawfile/m1.mp4`) |
| `tenbit_test.mp4` | `AwAUITools` Windows head (10-bit test input) |

Use any H.264/AAC samples with the matching codec/bit-depth you want to exercise; file names must match the references in the probe `.csproj`/`README` files. The media core repository's own CC0 synthetic samples are under `LingFan.Media/Resources/Video/CC/synthetic-cc0/` if you need a small known-content clip.