# Tiny10Speeder

**A practical Windows performance-tuning toolkit for older PCs.**

Built for Windows 10 x64 and resource-constrained systems. The focus is reversible Windows configuration, especially video playback and cloud gaming workloads.

> **Project status:** Experimental personal project. The first real-world target is a Samsung NP355V5C (AMD A6-4400M, 8 GB RAM, Tiny10). The project is not yet a stable public release. Unsupported settings are skipped and original power settings are preserved for restoration.

## Core tuning features

### Hardware-aware power engine
- Creates a separate Tiny10Speeder power plan and preserves the original active plan.
- Configures processor minimum/maximum state, energy performance preference (EPP), boost mode and core parking where exposed by CPU/firmware.
- Balanced, efficiency and maximum-responsiveness profiles.
- Unsupported CPU controls are skipped rather than assumed to exist.

### Video playback and cloud-streaming profile
- Uses Windows multimedia power-plan settings to favour video playback performance and quality.
- Sets the wireless adapter to maximum performance while plugged in, when the driver exposes the setting.
- Leaves the battery wireless power policy unchanged.
- Designed for browser video and cloud gaming workloads such as GeForce NOW.
- Includes an optional link to the open-source h264ify extension, which can steer YouTube towards H.264 on older graphics hardware.
- Opens Opera GX system settings so graphics acceleration can be enabled manually when supported by the installed driver.
- Unsupported hidden settings are skipped safely.

### Practical Windows controls
- Reversible current-user startup manager for Run / RunOnce entries and Startup-folder shortcuts.
- Native Windows drive optimisation using `defrag /O`, allowing Windows to choose the correct SSD or HDD operation.
- Reduce selected Windows visual effects and transparency, with saved original values.
- Clean old temporary files while skipping locked files and reparse points.
- Open Windows graphics settings, Game Mode settings and Opera GX system settings.
- On-demand CPU forensics: a two-second sample showing total CPU, user time, kernel time excluding idle, and top per-process CPU consumers. This helps distinguish a busy application from driver/kernel/system activity without a permanent polling loop.
- Restore the original power plan and saved visual settings.

### Lightweight system-tray companion
- Can minimise to the Windows notification area and remain available without an open window.
- Optional current-user startup entry launches it hidden and applies the Streaming / GeForce NOW power profile once at sign-in.
- Tray menu provides quick access to the main window, the streaming profile and Exit.
- No polling loop, CPU monitor, process monitor, adaptive governor, benchmark suite or diagnostic report exporter. The tray process stays idle until you choose an action.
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

GitHub Actions builds a self-contained Windows x64 executable and packages it as a portable ZIP. Download the `Tiny10Speeder-win-x64` artifact from the latest successful [Actions run](https://github.com/HamWebDevs/Tiny10Speeder/actions).

## Safety and engineering principles

1. Preserve original settings and provide a restore path.
2. Never disable Defender, firewall, Windows Update or other security protections.
3. Never mass-disable Windows services or apply unexplained registry folklore.
4. Prefer documented Windows power settings and detect unsupported capabilities.
5. Do not promise a speed increase without repeatable real-world testing.
6. Aggressive CPU profiles can increase heat, fan noise and battery drain.
7. No kernel patching, boot-file modification, microcode changes or driver binary modification.

## Roadmap

- More reversible, workload-specific Windows settings for browsers and video decoding.
- Better handling of per-app graphics preferences on systems with multiple GPUs.
- More targeted network-adapter options with clear AC/battery trade-offs.
- A cleaner guided interface with explanations before applying changes.
