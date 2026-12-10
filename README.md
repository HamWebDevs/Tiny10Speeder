# Tiny10Speeder

**A practical Windows performance-tuning toolkit for older PCs.**

Built for Windows 10 x64 and resource-constrained systems. The focus is reversible Windows configuration, especially video playback and cloud gaming workloads.

> **Project status:** Experimental personal project. The first real-world target is a Samsung NP355V5C (AMD A6-4400M, 8 GB RAM, Tiny10). Version 0.9.0 is an experimental personal-use build; use the restore options and review each change before applying it. Unsupported settings are skipped and original power settings are preserved for restoration.

## Core tuning features

### Hardware-aware power engine
- Creates a separate Tiny10Speeder power plan and preserves the original active plan.
- Configures processor minimum/maximum state, energy performance preference (EPP), boost mode and core parking where exposed by CPU/firmware.
- Balanced, efficiency and maximum-responsiveness profiles.
- Unsupported CPU controls are skipped rather than assumed to exist.

### Video playback and cloud-streaming profile
- Uses Windows multimedia power-plan settings to favour video playback performance and quality.
- Uses efficient CPU boost preference, low energy preference and an unparked-core preference on AC power, without forcing maximum clocks.
- Disables PCIe link-state power saving and USB selective suspend on AC power during an active streaming session where exposed by the platform.
- Sets the wireless adapter to maximum performance while plugged in, when the driver exposes the setting.
- Leaves battery processor, USB, PCIe and wireless policies unchanged.
- Designed for browser video and cloud gaming workloads such as GeForce NOW.
- Includes an optional link to the open-source h264ify extension, which can steer YouTube towards H.264 on older graphics hardware.
- Opens Opera GX system settings so graphics acceleration can be enabled manually when supported by the installed driver.
- Opens Opera GX's inactive-tab snoozing, Battery Saver, performance/memory and background-app settings directly. These use Opera's own Chromium scheduling and tab lifecycle controls instead of a risky external process-priority hack.
- Adds an on-demand `opera://discards` shortcut to inspect Chromium tab lifecycle state, including visibility, freezing and discard eligibility. Per-tab discard/freeze actions remain manual so active playback, calls, uploads and unsaved work are not disrupted.
- Adds a direct `opera://settings/performance` shortcut to reach Memory Saver and related browser-native controls where the installed Opera GX version exposes them. The app does not force browser flags, rewrite profile databases or apply blanket renderer priority reductions.
- Adds direct shortcuts to `opera://gpu` and `opera://media-internals`. The first shows whether Video Decode is available; the second shows the decoder selected for an active video, helping distinguish GPU decoding from CPU software decoding.
- Decoder inspection is on-demand only. Tiny10Speeder does not scrape browser internals, collect browsing data or run a background media monitor.
- GX Control remains the browser-native place to inspect and limit CPU/RAM/network use. Avoid a hard CPU cap during video playback or GeForce NOW because it can throttle the foreground workload too.
- Unsupported hidden settings are skipped safely.

### Legacy Video Compatibility Engine
- Adds an on-demand compatibility window that identifies the installed graphics adapter through Windows CIM/WMI and matches only known hardware profiles. It performs no background polling and sends no hardware information anywhere.
- Includes a specific AMD A6-4400M / Radeon HD 7520G profile: H.264/AVC is the preferred browser target; the older UVD generation also supports legacy VC-1 and MPEG-2 decode. VP9, AV1 and HEVC are not fixed-function decode formats for this GPU and can fall back to CPU decoding.
- Offers a direct link to Enhanced h264ify, which can steer YouTube away from VP8/VP9/AV1 and towards H.264. This affects YouTube only, requires the user to install/configure the extension, and can reduce available resolutions on some videos.
- Opens Opera GPU capabilities and media internals for verification. A YouTube `avc1` codec label confirms H.264 delivery; the active decoder entry is needed to tell whether the GPU or CPU performs decoding.
- Does not modify browser flags, install codecs or drivers, patch AMD binaries, bypass DRM, or intercept protected streams. Unknown GPUs receive generic guidance rather than guessed codec claims.

### Targeted shell recovery
- Can restart only the Windows Start menu host when it becomes stuck or sluggish. Windows recreates it on next use; Explorer and open File Explorer windows are not terminated.
- This is a recovery action, not a claim that restarting the shell permanently fixes a slow Start menu. Persistent delay can still come from system-wide CPU contention, storage latency or a damaged Windows image.

### Adaptive memory-pressure guard
- Uses Windows Memory Manager low/high physical-memory resource notifications. The companion blocks on native notification handles and does not poll memory or enumerate processes.
- Reports low-memory transitions with current available physical memory and memory-load percentage, then reports recovery when Windows signals the high-memory state.
- Offers a direct shortcut to Opera's Chromium tab lifecycle page for manual, selective memory relief. It never kills applications, force-closes tabs, trims other processes or changes pagefile settings automatically.
- The notification watcher is optional, can be switched off, and uses one background wait thread plus native notification handles.

### Memory and legacy graphics safeguards
- Adds an administrator-approved recovery action to restore Windows-managed pagefile sizing. It does not force a fixed pagefile size and requires a restart to take effect.
- Keeps Windows memory compression, the pagefile and core memory-management services under Windows control; no registry folklore or blanket service disabling.
- Provides a direct link to AMD's official A6-4400M / Radeon HD 7520G support page. AMD classifies this APU as legacy and lists no further driver releases; the final Windows 10 WHQL package shown is Catalyst 15.7.1 (July 2015), with a later Crimson 16.2.1 beta. Driver installation remains a deliberate manual decision, not an unattended app action.
- Hardware video decoding depends on the installed Radeon driver, codec, browser build and stream format. The app does not claim that enabling browser acceleration guarantees hardware decoding.

### Practical Windows controls
- Reversible current-user startup manager for Run / RunOnce entries and Startup-folder shortcuts.
- Native Windows drive optimisation using `defrag /O`, allowing Windows to choose the correct SSD or HDD operation.
- Reduce selected Windows visual effects and transparency, with saved original values.
- Clean old temporary files while skipping locked files and reparse points.
- Open Windows graphics settings, Game Mode settings and Opera GX system settings.
- Event-driven automatic foreground-app mode: a Windows foreground-window event hook detects when Opera GX or GeForce NOW becomes active, applies a workload-specific power profile, then restores the original power plan when you switch away. No polling loop or process scanning. An automatic-session recovery marker survives an unexpected process or system termination; on the next launch, the app restores the original plan only if its own custom plan is still active.
- Restore the original power plan and saved visual settings. The settings backup is written atomically so an interrupted write does not destroy the previous valid backup.

### Lightweight system-tray companion
- Can minimise to the Windows notification area and remain available without an open window.
- Optional current-user startup entry launches it hidden. If automatic foreground-app mode is enabled, it detects Opera GX / GeForce NOW foreground sessions and switches profiles only while they are active.
- Tray menu provides quick access to the main window, the streaming profile, automatic Opera / GeForce NOW toggle and Exit.
- No polling loop, CPU monitor, process monitor, benchmark suite or report exporter. Foreground detection is event-driven and the tray process otherwise stays idle.
- Runs as the signed-in user by default; administrator approval is requested only by individual operations that need it.

## Build

Requirements:
- Windows 10 x64
- .NET 8 SDK

```powershell
dotnet restore .\Tiny10Speeder\Tiny10Speeder.csproj
dotnet build .\Tiny10Speeder\Tiny10Speeder.csproj -c Release --no-restore
dotnet publish .\Tiny10Speeder\Tiny10Speeder.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
```

GitHub Actions reads the version directly from the project file, builds a self-contained Windows x64 executable and publishes a versioned standalone EXE plus portable ZIP. A workflow-dispatch run or `v*` tag publishes a GitHub Release with both files attached. Download build artifacts from the latest successful [Actions run](https://github.com/HamWebDevs/Tiny10Speeder/actions).

## Safety and engineering principles

1. Preserve original settings and provide a restore path.
2. Never disable Defender, firewall, Windows Update or other security protections.
3. Never mass-disable Windows services or apply unexplained registry folklore.
4. Prefer documented Windows power settings and detect unsupported capabilities.
5. Do not promise a speed increase without repeatable real-world testing.
6. Aggressive CPU profiles can increase heat, fan noise and battery drain.
7. No kernel patching, boot-file modification, microcode changes or driver binary modification.

## Roadmap

- Validate foreground session detection and power-plan restoration on real hardware.
- Validate native low/high memory notifications on Windows 10 and tune the response based on real workloads.
- Add capability-aware browser process controls only where they can be proven safe and reversible.
- Improve shell recovery and responsiveness without disabling Windows search, indexing or shell components.
- Validate the legacy video compatibility profile and actual hardware decode path on the target laptop.
- Continue testing memory and network policies against real hardware rather than applying generic registry bundles.
