# TeamsLoopBGSwap: design and plan (as built)

> A portable Windows tool (one `.exe`) that replaces the built-in **animated** backgrounds of the new Microsoft Teams client with your own videos or animated images, and restores the originals.
>
> Status, 17 Dec 2026: **version 1.0.5.**
>
> - The Core library and its 91 tests pass on Linux with FFmpeg 6.1 and 9.1, on .NET Framework 4.8 (under Mono there). Animated WebP needs FFmpeg 9.
> - The WPF app compiles in Release with analyzers on and warnings treated as errors.
> - It has **not been run on Windows yet** (see §9).

## 1. Decisions after the review

| Topic | Decision |
|---|---|
| Name | **TeamsLoopBGSwap** (exe `TeamsLoopBGSwap.exe`, data folder `%LOCALAPPDATA%\TeamsLoopBGSwap`) |
| Teams integration | **None.** The app does not detect, warn about, quit or restart Teams. If a file is in use, the error says to close the program that holds it (for example Teams) and try again. |
| FFmpeg install | The app may run `winget install --id Gyan.FFmpeg -e`, in a **visible cmd window that closes when it's done**. It then detects FFmpeg again without a restart. |
| Backups | Each file is backed up right before its **first** replacement. |
| Scaling default | **Fill (crop)** |
| Language | English only |

Changes compared with the first plan:

- **FFMpegCore is not used.** CliWrap starts ffmpeg/ffprobe, and the ffprobe JSON is parsed with source-generated System.Text.Json. Exact control of the filter graph and timing flags mattered more than a wrapper.
- **Core targets netstandard2.0**, not net48. The WPF app is still net48, and so are the tests, so they run on the same runtime as the app.
- **The exact-timing recipe changed** after testing real FFmpeg (§5).

## 2. What we know about Teams

- **Location and names.** The built-in animated backgrounds are MP4s in `%LOCALAPPDATA%\Packages\MSTeams_8wekyb3d8bbwe\LocalCache\Microsoft\MSTeams\Backgrounds`, named like `feelingDreamy2Animated_v=0.1.mp4`. Custom still images live in `Uploads`, which the app ignores.
- **Download on demand.** Teams downloads each animated background the first time it is selected, so the list can be shorter than Teams' picker.
- **Thumbnails.** After a swap, Teams' picker keeps the old thumbnail, while the preview and the call show the new video.
- **Locking and caching.** Teams can keep the file open ("in use") and may only show the new video after a restart.
- **Support.** Video backgrounds are undocumented and unsupported by Microsoft, so a Teams update can undo or break a swap.

## 3. Architecture

```
src/TeamsLoopBGSwap.Core (netstandard2.0)
  Models/          records: TeamsInstallation, TeamsBackground, MediaInfo, ConversionOptions, ConversionPlan,
                   PreparedMedia, FfmpegInstallation, BackupEntry, AppSettings, SwapResult, …
  Abstractions/    interfaces for every repository and service
  Repositories/    TeamsBackgroundRepository (folder listing and FileSystemWatcher),
                   JsonBackupRepository (backups.json), JsonSettingsRepository (settings.json)
  Services/        Teams: TeamsLocator, BackgroundNameFormatter
                   Ffmpeg: FfmpegLocator, FfmpegService, WingetFfmpegInstaller, FfmpegOutputParser, FfmpegProgressParser
                   Media: FfprobeMediaProbe, ConversionPlanner, FfmpegMediaConverter, ConversionValidator,
                          MediaPreparationService (cache), FfmpegThumbnailService, PreviewCopyService,
                          FfmpegPreviewAnimationService (decoded preview frames)
                   Backups: BackupService, BackgroundSwapService
                   Settings: SettingsService
  Infrastructure/  SystemEnvironment (PATH plus registry PATH), AppPaths, CliProcessRunner, FrameCollectorStream, VisibleConsoleRunner,
                   Sha256FileHasher (cached), SafeFileWriter (atomic File.Replace with retries), JSON contexts,
                   CoreLog ([LoggerMessage])
src/TeamsLoopBGSwap.App (net48 WPF, WinExe, Costura.Fody)
  App.xaml(.cs)    Generic Host (DisableDefaults), Serilog file log, global exception handling
  Hosting/         AddTeamsLoopBGSwapUi()
  ViewModels/      MainWindowViewModel, SwapViewModel, SettingsViewModel, TeamsBackgroundItemViewModel,
                   FfmpegSetupCoordinator, MediaFacts, OptionItem<T>
  Views/           MainWindow (FluentWindow, Mica, TitleBar), Pages/SwapView, Pages/SettingsView, Dialogs/FfmpegSetupContent
  Controls/        FrameAnimationPlayer (seamless loop of decoded frames), LoopingVideoPlayer (MediaElement, muted, no controls);
                   both pause when minimised
  Services/        DialogService (ContentDialog), SnackbarNotificationService, FilePickerService (Ookii folder picker),
                   ShellService, AppThemeService, WpfUiDispatcher, AppLog
tests/TeamsLoopBGSwap.Core.Tests (xUnit v3 on Microsoft Testing Platform, NSubstitute, AwesomeAssertions, MockFileSystem)
```

**Patterns**

- **Dependency injection:** Generic Host with `AddTeamsLoopBGSwapCore()` and `AddTeamsLoopBGSwapUi()`.
- **Repositories** hold the data stores and make no decisions; **services** hold the logic.
- **MVVM** with CommunityToolkit.Mvvm partial properties and `[RelayCommand]`, and view-model-first navigation through DataTemplates.
- Expected failures come back as results (`SwapResult`, `FileWriteResult`); bugs throw exceptions.

**Packages** (versions pinned in `Directory.Packages.props`)

| Area | Packages |
|---|---|
| App | WPF-UI 4.3.0, CommunityToolkit.Mvvm 8.4.2, Microsoft.Extensions.Hosting 11.0.1, Serilog.Extensions.Hosting 11.0.1, Serilog.Sinks.File 8.0.0, Microsoft.Xaml.Behaviors.Wpf 1.1.161, Ookii.Dialogs.Wpf 5.0.1, Fody 6.9.3, Costura.Fody 6.2.0 |
| Core | CliWrap 3.12.0, System.Text.Json 11.0.1, TestableIO.System.IO.Abstractions.Wrappers 23.1.1, Microsoft.Bcl.TimeProvider 11.0.1, Microsoft.Win32.Registry 5.0.0, Microsoft.Extensions.*.Abstractions 11.0.1 |
| Build | PolySharp 1.17.1 |
| Tests | xunit.v3 4.0.4, NSubstitute 6.2.0, AwesomeAssertions 9.6.0, TestableIO TestingHelpers 23.1.1 |

**Build settings**

- Everything targets .NET Framework 4.8 (the Core library netstandard2.0). The .NET 10 SDK is only the build tool that SDK-style projects need: Visual Studio 2026 includes it, and `global.json` pins it as Cursor-Installer-Creator does. `LangVersion latest` (C# 14), nullable, implicit usings and `AnalysisLevel latest-recommended`.
- Warnings are errors in Release.
- PDBs are embedded, `EnableWindowsTargeting` lets the app build off Windows, and the solution is a `.slnx` with Central Package Management.

## 4. Key flows

**Startup**

1. Load the settings, then apply the theme: system (watched), light or dark.
2. Locate FFmpeg. If it isn't found, show an InfoBar with "Set up FFmpeg…".
3. Locate Teams, list the backgrounds, start the watcher and select the last used background.

**FFmpeg detection** checks, in order, and takes the first valid hit:

1. The path saved in Settings.
2. Every directory on `PATH`. This uses the process PATH plus a **fresh** read of the user and machine PATH from the registry, so an FFmpeg installed while the app runs is found too.
3. `%LOCALAPPDATA%\Microsoft\WinGet\Links\ffmpeg.exe`.
4. `WinGet\Packages\Gyan.FFmpeg*\**\ffmpeg.exe`.
5. Chocolatey, Scoop, `%ProgramFiles%\ffmpeg\bin` and `C:\ffmpeg\bin`.

A hit counts as valid when `ffprobe` sits next to it and `-version`, `-encoders` and `-filters` run successfully.

**Install:** the setup dialog offers *Install with winget*, *Locate ffmpeg.exe…* or *Not now*, plus a link to ffmpeg.org. Install opens `cmd.exe /c title … & winget install --id Gyan.FFmpeg --exact --source winget --accept-package-agreements --accept-source-agreements` in a visible window, waits for it to exit, then detects FFmpeg again.

**Pick a file, convert, preview**

1. ffprobe decides the type by content: video, animated image or still image.
2. Still images are rejected with a hint. Animated WebP on FFmpeg older than 9 gets an "update FFmpeg" hint.
3. The file is converted into the cache, keyed by the source hash, the plan arguments and the FFmpeg version. Progress and Cancel are shown.
4. The output is validated, then looped on the left: you see exactly what Teams will get. See §7 for how the preview loops.
5. Changing the target size or the conversion options starts a new conversion.

**Apply**

1. Make sure a validated output and the target file exist.
2. `EnsureBackupAsync`: copy the original, verify its hash and record it in the manifest. If Teams changed the file since the last swap, keep the old backup as `.bak` and back up the new original.
3. `SafeFileWriter` copies the output to `<target>.tlbs.tmp`, then calls `File.Replace`, retrying 3 times on sharing violations.
4. Verify the hash of the replaced file and record the applied source.
5. Show a snackbar with **Undo**.

**Restore** uses the same atomic replace from the backup and verifies against the original hash. **Restore all** asks for confirmation first. Backups are never deleted.

## 5. Conversion recipe (verified with FFmpeg 6.1 and 9.1)

**Animated image, exact timing (the default)**

```
-filter_complex "[0:v:0]format=rgba,split[fg][base];[base]drawbox=c=black:replace=1:t=fill[bg];[bg][fg]overlay=format=auto[flat];
                 [flat]scale=W:H:force_original_aspect_ratio=increase:force_divisible_by=2:flags=lanczos,crop=W:H,setsar=1,scale=out_range=tv,format=yuv420p[v]"
-map [v] -fps_mode passthrough -enc_time_base 1:1000 -frames:v N
-c:v libx264 -preset slow -crf 20 -profile:v high -tune animation -bf 0 -pix_fmt yuv420p -an -sn -dn -map_metadata -1 -movflags +faststart
```

What testing showed:

- Without `-enc_time_base`, passthrough snaps timestamps to `1/tbr`. A GIF with a guessed 20 fps lost its 20 ms frames.
- With B-frames, the MP4 muxer derived wrong durations from the shifted decode timestamps.
- With `-bf 0`, the packet durations including the **last** frame's come out exact (for example 20/50/100/150/1000 ms and a 1.32 s total).
- The validator compares the **displayed** frame durations (timestamp deltas, plus stream end minus the last timestamp) with ±2 ms tolerance. ffprobe's per-frame `duration_time` is not reliable for MP4s.
- Source frame durations also come from timestamp deltas. Only the last frame uses `duration_time`. The GIF and WebP demuxers show frames of 10 ms or less for 100 ms, like browsers, and the timestamps reflect that. The WebP decoder still reports the raw durations, so a WebP with 10 ms frames failed validation in 1.0.3. One limit remains: if a WebP's **last** frame is 10 ms or shorter, it keeps that short duration, because ffmpeg encodes the last frame with the decoder's raw value.
- **Animated AVIF has several video streams.** FFmpeg 6.1 shows the animation, plus a gray alpha stream when the file is transparent. FFmpeg 9.1 also puts the cover image, and its alpha, in front as one-frame streams. Reading the first stream made 1.0.4 reject every animated AVIF as a still image on FFmpeg 9.1.
  - The probe now takes the video stream with the most frames; on a tie it takes the first, which is the color stream.
  - The filter graph uses that stream's index, `[0:N]`.
  - A gray stream with the same frame count and size is merged back with `alphamerge` before flattening. Without it, transparent areas showed whatever color was stored under them.
- **Colour range:** FFmpeg 9.1 keeps a full-range source's colour range, so a full-range AVIF came out as `yuvj420p`. `scale=out_range=tv` before the final `format=yuv420p` gives limited-range output on every version. This also covers full-range videos, such as OBS recordings.

**Other cases**

| Case | Recipe |
|---|---|
| Constant timing (compatibility) | `tpad=stop_mode=clone:stop_duration=<last frame>` before `fps=<rate>`, plus `-fps_mode cfr -t <loop length>`. The rate is 1000 / gcd(frame delays in ms), scaled up to at least 10 fps and capped at 60 fps. Without `tpad`, the `fps` filter drops the last frame's duration. |
| Videos | Passthrough with `-enc_time_base demux`, or `fps=30` / `fps=60` with `-fps_mode cfr` when over the limit. HDR is tone-mapped (zscale + tonemap) when available. Audio is always removed. |
| Scaling | Fill (`crop`), Fit (`pad` in the background colour), Stretch. A "sharp pixels" option uses `flags=neighbor`. |
| Encoder | libx264, falling back to `h264_mf`, then `libopenh264` (8 Mbps). |

## 6. Backups

- **Where:** `%LOCALAPPDATA%\TeamsLoopBGSwap\Backups\<PackageFamilyName>\<file>` and `backups.json`. Each entry holds the original hash and size and the backup time, plus the applied hash, applied source name and applied time.
- **States** come from comparing hashes: `Original`, `Replaced` and `ChangedExternally` ("Updated by Teams").

## 7. UI

The UI follows the preview without the Teams-running parts.

- **Main page:** two cards.
  - Left: choose or drop a file, converted preview, facts, output summary, Scaling.
  - **Seamless preview:** `MediaElement` loops by seeking back to the start on `MediaEnded`, which pauses or jumps at every restart. On a short animation that was mistaken for wrong conversion timing, although Teams loops the file correctly. So `FfmpegPreviewAnimationService` decodes the converted MP4 (the exact file Teams gets) into BGRA frames at 640 px wide, with each frame's displayed duration. `FrameAnimationPlayer` copies the current frame into one `WriteableBitmap` on `CompositionTarget.Rendering`, picking the frame from a `Stopwatch`. The loop is gapless and frame-exact, to the display's refresh. Memory is capped at 160 MB: longer clips get smaller frames, down to 320 px wide (about 700 frames at 16:9). Anything longer, or any decoding problem, falls back to `LoopingVideoPlayer`.
  - Right: Teams background dropdown with thumbnails and badges, preview of a copy, facts, status.
- **Footer:** backup summary, *Restore original*, *Restore all…*, *Apply to Teams*.
- **Title bar:** the minimise, maximise and close buttons span the full 48 px height, so their glyphs line up with the title. `Behaviors/CaptionButtonLayout.cs` sets the height directly on WPF UI's template parts once the title bar is loaded. Overriding WPF UI's `TitleBarButton` style removed its width, template and command at runtime in 1.0.1, so its styles are not overridden.
- **Cursors:** every interactive control shows the hand cursor, or the arrow while disabled.
  - Inside the window, a global `Mouse.QueryCursor` class handler (`Behaviors/HandCursor.cs`) covers buttons, checkboxes, toggle switches, combo boxes and their items, list and menu items, tabs and sliders. Scrollbars and settings cards keep the arrow.
  - WPF UI reports the caption buttons to Windows as non-client areas (`HTMINBUTTON`, `HTMAXBUTTON`, `HTCLOSE`), which keeps Windows 11 Snap Layouts working. Windows then sets the cursor there, so a `WM_SETCURSOR` hook (`Behaviors/CaptionButtonCursor.cs`) sets the hand for those codes.
- **Settings:**

  | Section | Settings |
  |---|---|
  | Appearance | Theme |
  | FFmpeg | Status, path, capabilities; Install, Detect again, Browse |
  | Microsoft Teams | Backgrounds folder; Open, Change, Find automatically |
  | Conversion | Scaling, frame timing, CRF slider, background colour, frame rate limit, sharp pixels |
  | Backups | Folder, Restore all |
  | About | Version, log folder |

## 8. Tests (91)

**Unit tests**

- Display names and natural sort.
- Teams locator and listing.
- FFmpeg version, encoder and filter parsing; candidate order; winget discovery.
- Progress parsing.
- Planner arguments for every mode, the constant-rate maths and the validator.
- Backup and restore state machine on MockFileSystem: apply, restore, apply twice, "updated by Teams", restore all, missing backup, missing output, manifest reload.
- Settings round trip and corrupt file.
- Every Core service registration can be built (`ValidateOnBuild`).
- The stream with the most frames is used, rather than an AVIF cover image. A matching gray stream becomes the alpha. The filter graph uses those stream indexes.
- Preview timing: frame lookup by elapsed time, wrap-around, zero-length frames; preview size versus the memory budget; frame collection across partial writes.
- Source frame durations follow the timestamps that ffmpeg encodes (WebP frames of 10 ms or less).

**Integration tests with real FFmpeg**

- GIF (20/50/100/150/1000 ms with transparency), APNG (40/80/120/500 ms) and animated WebP (60/120/240 ms, FFmpeg 9+) keep their exact frame durations.
- Constant mode keeps the loop length.
- A 60 fps video with audio comes out at 30 fps without audio.
- A full-range video comes out in limited range (`yuv420p`); FFmpeg 9.1 made it `yuvj420p` before 1.0.5.
- Still images are recognised.
- Thumbnails and preview copies are created.
- WebP frames of 10, 0 and 5 ms come out as 100 ms each (FFmpeg 9+).
- Preview frames decoded from a converted GIF: 5 distinct frames with 20/50/100/150/1000 ms.
- Animated AVIF (20/50/100/150/1000 ms) keeps its exact frame durations on FFmpeg 6.1 and 9.1.
- In a transparent AVIF, the transparent areas take the background colour (white in the test), not the magenta stored under them.

The tests target net48 only, like the app. On Linux they run under Mono 6.8: 91 passed with FFmpeg 9.1, and 89 passed with 2 skipped with FFmpeg 6.1 (animated WebP needs FFmpeg 9). This run catches bugs that only happen on .NET Framework. With the 1.0.2 `PipeTarget.Merge` code put back, the four conversion tests fail with the `NotSupportedException` users saw.

## 9. Verification on Windows

Done:

- [x] The owner ran builds up to 1.0.3. The exe starts, videos and WebP convert, both previews play, and an applied WebP loops correctly in Teams.
- [x] CI on `windows-latest` builds the app and runs every test on .NET Framework 4.8 with FFmpeg 9.1.

Still open:

- [ ] Run `TeamsLoopBGSwap.exe` with no `.exe.config` next to it. That is how the release ships it.
- [ ] Check the look in light and dark, with Mica on Windows 11 and the fallback on Windows 10.
- [ ] Check that the left preview of a short GIF or WebP loops without a pause or jump (1.0.4 and later), and that very long clips fall back to the video player.
- [ ] winget install in the visible console window, then FFmpeg detected without restarting the app.
- [ ] A swap while Teams is open (the "in use" message).
- [ ] The first release through `publish.yml`.

## 10. Risks

| Risk | Mitigation |
|---|---|
| Teams changes its folders or names, or re-downloads files | All Teams knowledge sits in `TeamsLocator` and the repository; "Updated by Teams" detection; clear errors |
| File in use | Atomic replace with retries, then a clear "close Teams and try again" message |
| Teams handles VFR badly | Constant timing mode |
| `MediaElement` needs the Windows Media Player components (N editions) | The preview shows a message; the converted file itself is unaffected |
| `MediaElement` pauses or jumps every time it loops | The left preview uses `FrameAnimationPlayer` for clips that fit in 160 MB of decoded frames. The right preview of a Teams file (10 s or longer) still uses `MediaElement` |
| FFmpeg build without libx264 | `h264_mf` / `libopenh264` fallback |
| Animated WebP on FFmpeg below 9 | Explicit "update FFmpeg" message |
| Modern C# on .NET Framework is not officially supported | Only compiler-level features are used, with PolySharp polyfills; CI builds every change |
| Costura is in maintenance mode | Works for net48. The shared CI fails the build if a DLL shows up next to the exe |
| A library behaves differently on .NET Framework. CliWrap 3.12's `PipeTarget.Merge` throws `NotSupportedException` there, which broke every conversion up to 1.0.2 | `CliProcessRunner` uses a single `PipeTarget.ToDelegate` target. The net48 tests run real conversions on Windows CI, or under Mono on Linux. A failure the app doesn't expect while preparing a file now shows on the source card, with Details |

## 11. CI and releases

The workflows only wire up the shared .NET Framework workflows in `Florian-Noever/Florian-Noever` at `@v1`, following Cursor-Installer-Creator's layout.

- **Shared workflows:** `dotnet-framework-ci.yml` and `dotnet-framework-publish.yml`, built on the `dotnet-framework-pack` action, are the counterparts of `tool-ci.yml`, `tool-publish.yml` and `tool-pack` in `Der-Floh/Der-Floh`.
  - They share the same MSBuild build with the runner's Visual Studio, the same exe checks and the same release upload.
  - The Florian-Noever versions also install the .NET SDK and can run an optional `test-project`.
- **`ci.yml`** (pushes to `main` and pull requests) has three jobs:
  - `tests.yml`;
  - `dotnet-framework-ci.yml`, which builds `src/TeamsLoopBGSwap.App` as `0.0.0-ci.<run>`, fails if a DLL would ship next to the exe, and keeps the exe for 14 days;
  - `dependabot-automerge.yml`, which squash-merges Dependabot's minor and patch updates once both other jobs pass.
- **`publish.yml`** runs when a release is published. It runs `tests.yml`, then `dotnet-framework-publish.yml`, which:
  - resolves the version from the tag (`v1.2.3` or `v1.2.3-beta.1`);
  - builds with `-p:Version`;
  - checks that the exe's product version matches the tag;
  - uploads the exe to the release and attests it, since the repository is public.
- **`tests.yml`** keeps .NET Framework 4.8 throughout, as the tool workflows do:
  - it installs FFmpeg with Chocolatey;
  - it builds the test project with `microsoft/setup-msbuild` and the runner's Visual Studio;
  - it runs the net48 test exe directly.

  It is local because the shared workflows don't install FFmpeg, so their `test-project` step would skip every conversion test. The shared workflows therefore get no `test-project`, so the tests don't run twice.
- **Dependabot** updates GitHub Actions and NuGet weekly. The Microsoft.Extensions, Microsoft.Bcl and System.Text.Json updates come as one group, and the xunit.v3 updates as another.
