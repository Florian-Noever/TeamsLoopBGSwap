# TeamsLoopBGSwap

Use your own videos and animated images (GIF, APNG, animated WebP, AVIF) as **animated backgrounds in the new Microsoft Teams**, frame-exact.

Teams only lets you upload still images, but its built-in animated backgrounds are plain MP4 files on disk. TeamsLoopBGSwap converts your file into the MP4 that Teams expects and puts it in place of one of those backgrounds. The original is backed up first, so you can restore it at any time.

> Not affiliated with Microsoft. Custom video backgrounds are not supported by Microsoft; this tool swaps files in Teams' local cache, and a Teams update may undo the swap or stop it from working.

## Features

- **Two looping previews:** your converted video on the left, and the selected Teams background on the right. The left preview plays the converted MP4's own frames with their exact durations, so it loops seamlessly, as it does in Teams. Very long clips use the normal video player instead. The previews have no player controls, and the Teams file itself is never locked.
- **Teams backgrounds are found automatically** in `%LOCALAPPDATA%\Packages\MSTeams_*\LocalCache\Microsoft\MSTeams\Backgrounds`. Each one shows a thumbnail and an Original or Replaced badge, and the list updates live.
- **Any video or animated image works.** Animated images keep every frame's exact duration, because the result is a variable-frame-rate H.264 MP4. Videos are scaled to the size of the Teams video they replace, capped at 30 fps by default, and their audio is removed.
- **Backups and restore:** each original is backed up, with its SHA-256 recorded, before its first replacement. You can restore one background or all of them. If Teams updates a file, the app notices.
- **Fluent design:** WPF UI with Mica, and light, dark or system theme following your accent colour.
- **One portable `.exe`:** every dependency is embedded with Costura.Fody.

## Requirements

- Windows 10 or 11 with .NET Framework 4.8 (built into Windows 10 1903 and later).
- **FFmpeg**, which is not bundled. On first start the app offers to run `winget install --id Gyan.FFmpeg -e` in a visible console window that closes when it's done. You can also point it at an `ffmpeg.exe` you already have. Animated WebP needs FFmpeg 9 or later.
- The new Teams client (the `MSTeams_…` package). Teams downloads each animated background the first time you select it in its video effects, so click through them once if some are missing.

## Using it

1. Start `TeamsLoopBGSwap.exe`.
2. **Choose file…** (or drag a file onto the left card, or press Ctrl+O). The app converts it and loops the result.
3. Pick the Teams background to replace in the dropdown on the right.
4. **Apply to Teams.** If Teams is open and keeps showing the old video, restart Teams.
   Teams' own picker keeps showing the *old* thumbnail for that background; select it as usual.
5. **Restore original** or **Restore all…** puts the Teams files back. The snackbar after applying also has **Undo**.

If Windows reports that the file is in use, close Teams completely and apply again.

## Where files are kept

| What | Where |
|---|---|
| Settings | `%LOCALAPPDATA%\TeamsLoopBGSwap\settings.json` |
| Backups of the originals | `%LOCALAPPDATA%\TeamsLoopBGSwap\Backups\<Teams package>\`, plus the `backups.json` manifest |
| Converted videos, preview copies, thumbnails | `%LOCALAPPDATA%\TeamsLoopBGSwap\Cache\` |
| Logs (7 days) | `%LOCALAPPDATA%\TeamsLoopBGSwap\Logs\` |

Backups are never deleted automatically. If Teams replaces a file you had swapped, the next backup keeps the previous one as `*.bak`.

## Building

Everything targets .NET Framework 4.8. The app and the tests are `net48`, and the shared library is `netstandard2.0`. The projects are SDK-style, so building them needs Visual Studio 2026 or the .NET 10 SDK, which `global.json` pins.

```bash
dotnet build TeamsLoopBGSwap.slnx -c Release
```

The result is `src/TeamsLoopBGSwap.App/bin/Release/net48/TeamsLoopBGSwap.exe`, a single file. The `.exe.config` next to it only holds binding redirects and is optional.

The tests (xUnit v3) build into a .NET Framework 4.8 console runner, `tests/TeamsLoopBGSwap.Core.Tests/bin/Release/net48/TeamsLoopBGSwap.Core.Tests.exe`. Run it directly, or on Windows use:

```bash
dotnet test --project tests/TeamsLoopBGSwap.Core.Tests -c Release
```

The conversion tests run the real FFmpeg found on PATH, and are skipped if there is none. On Linux or macOS, run the same exe with Mono:

```bash
cd tests/TeamsLoopBGSwap.Core.Tests/bin/Release/net48 && mono TeamsLoopBGSwap.Core.Tests.exe
```

## CI and releases

The workflows call the shared .NET Framework workflows in [Florian-Noever/Florian-Noever](https://github.com/Florian-Noever/Florian-Noever/blob/main/.github/CI.md). They correspond to `tool-ci.yml` and `tool-publish.yml` in Der-Floh's shared CI:

| Workflow | When | What it does |
|---|---|---|
| `ci.yml` | Pushes to `main` and pull requests | Runs `tests.yml` and the shared `dotnet-framework-ci.yml`. The shared workflow builds the exe with MSBuild as `0.0.0-ci.<run>`, checks that no DLL ships next to it, and keeps it as an artifact for 14 days. It also merges Dependabot's minor and patch updates once both jobs pass. |
| `publish.yml` | A GitHub release is published | Runs `tests.yml`, then the shared `dotnet-framework-publish.yml`. That workflow builds the exe from the release tag, checks that the exe carries the tag's version, and uploads `TeamsLoopBGSwap.exe` to the release with a build-provenance attestation. |
| `tests.yml` | Called by both | Installs FFmpeg, builds the tests with the MSBuild of the runner's Visual Studio, and runs them on .NET Framework 4.8. The shared workflows don't install FFmpeg, so they would skip the conversion tests. |

To release, publish a GitHub release whose tag is the version, such as `v1.2.3` or `v1.2.3-beta.1`. The tag sets the exe's version, so `Directory.Build.props` doesn't need a bump. Don't turn on immutable releases, because the exe is attached after the release is published.

## How the exact frame timing works

1. ffprobe reads each frame's own duration from the animated image. Delays of 10 ms or less become 100 ms, like in browsers.
2. ffmpeg encodes with `-fps_mode passthrough -enc_time_base 1:1000 -bf 0`. Every frame keeps its original timestamp at millisecond precision. B-frames are off, so the MP4 sample durations, including the last frame's, match the source.
3. Transparent pixels are flattened onto the background colour with a `split`/`drawbox`/`overlay` filter graph. Both inputs come from the same frames, so the timing is kept.
4. After converting, the app probes the MP4 and checks the frame count and every frame's displayed duration (±2 ms) against the source. A mismatch is reported instead of being applied.

A *Constant* timing mode (Settings → Conversion) is available as a fallback if Teams ever stutters with variable frame rates.

## Project layout

```
src/TeamsLoopBGSwap.Core     netstandard2.0: models, repositories, services (Teams discovery, FFmpeg, conversion, backups)
src/TeamsLoopBGSwap.App      net48 WPF app: WPF UI, MVVM (CommunityToolkit.Mvvm), Generic Host DI, Costura.Fody
tests/TeamsLoopBGSwap.Core.Tests  xUnit v3 unit tests and real-FFmpeg conversion tests
PLAN.md                      design notes and decisions
```

## License

MIT. See [LICENSE](LICENSE).
