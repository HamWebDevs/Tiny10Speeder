# Tiny10Speeder

**A hardware-aware Windows performance and optimisation engine.**  
Built for Windows 10 x64, older PCs and resource-constrained systems, with reversible power tuning, live Windows internals, memory-pressure awareness and an adaptive CPU governor.

[![Build](https://github.com/HamWebDevs/Tiny10Speeder/actions/workflows/build.yml/badge.svg?branch=main)](https://github.com/HamWebDevs/Tiny10Speeder/actions/workflows/build.yml)
![Platform](https://img.shields.io/badge/platform-Windows%2010%20x64-0078D4)
![.NET](https://img.shields.io/badge/.NET-8.0-512BD4)
![Status](https://img.shields.io/badge/status-experimental-orange)

> **Project status:** Experimental personal project. The first real-world target is a Samsung NP355V5C (AMD A6-4400M, 8 GB RAM, Tiny10). It is not yet a stable public release. Changes are being developed against real Windows APIs and should be tested on each machine before relying on them.

## Proof-of-concept interface

![Tiny10Speeder dashboard concept](docs/images/tiny10speeder-dashboard-poc.svg)

*This is a designed UI concept to communicate the intended experience, not a screenshot captured from a running executable. The live WinForms interface is still evolving.*

## The five engine pillars

### 1. Intelligent Windows governor
- Hardware-aware profile selection using processor model, logical processor count, RAM, power source and system-drive type.
- Optional adaptive governor checks system context every 30 seconds.
- Five-minute stability window prevents profile oscillation; AC/battery transitions can be acted on immediately.
- User can turn adaptive mode off without changing the currently selected power profile.

### 2. Memory intelligence
- Reads physical memory totals, available memory and Windows memory-load percentage through `GlobalMemoryStatusEx`.
- Classifies available-memory pressure as low, moderate, high or critical.
- Provides practical recommendations rather than running dubious RAM cleaners, flushing standby lists or forcibly trimming every process.
- Memory pressure is context for decisions, not a reason to kill applications automatically.

### 3. Hardware-aware power engine
- Creates a separate Tiny10Speeder power plan and preserves the original active plan.
- Configures processor minimum/maximum state, energy performance preference (EPP), boost mode and core parking where exposed by CPU/firmware.
- Balanced, efficiency and maximum-responsiveness profiles.
- Detects battery operation and adapts profile recommendations.
- Unsupported settings are skipped rather than assumed to exist.

### 4. Windows internals
- Live sampling of processor DPC time, interrupt time, processor queue length and context switches per second where Windows performance counters are available.\n- Reads CPU performance/utility counters and physical-disk transfer latency/queue depth when the Windows image exposes them. This helps separate CPU scheduling pressure from a storage bottleneck.
- Per-process CPU sampling and optional Windows process power throttling (EcoQoS-style execution-speed policy).
- Uses these signals to distinguish ordinary application CPU use from kernel/driver-side activity.
- Missing counters are treated as unavailable, not as zero activity.

### 5. Adaptive optimisation
- A live governor combines hardware capability, power state and memory pressure.
- Stability window reduces profile flapping.
- Every tuning action is explicit or enabled by the user; no background service is installed.
- Core optimisation remains local and offline. No cloud AI dependency is required.

## Additional optimisation tools

- **Reversible startup manager:** view current-user Run / RunOnce entries and Startup-folder shortcuts. Disable selected entries with a local backup and restore them later. It deliberately does not modify machine-wide startup keys.
- **Service startup advisor:** read-only inventory of automatic services, current state and likely third-party service paths. It does not disable services because dependencies and trigger-start behaviour matter.
- **Native storage maintenance:** launches Windows `defrag /O` for the system drive, allowing Windows to select the correct SSD or HDD maintenance operation. Administrator approval is requested by Windows.
- **Repeatable CPU / memory benchmark:** short prime-throughput and memory-copy tests establish a local baseline and compare later runs. Results are synthetic and must be repeated under similar power, thermal and background-load conditions.

## Existing Windows controls
- Reduce selected Windows visual effects and transparency, with saved original values.
- Clean old temporary files while skipping locked files and reparse points.
- Restore the original power plan and saved visual settings.
- Open Windows Startup Apps, Task Manager and Opera GX system settings.
- Select a running process and request a lower-power execution mode, or restore its normal process power mode.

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
2. Never disable Defender, firewall, updates or other security protections.
3. Never mass-disable Windows services or apply unexplained registry folklore.
4. Prefer documented Windows APIs and detect unsupported hardware/OS capabilities.
5. Do not promise a speed increase without repeatable measurements.
6. Aggressive CPU profiles can increase heat, fan noise and battery drain.
7. No kernel patching, boot-file modification, microcode changes or driver binary modification.

## Repository topics / discoverability
Suggested GitHub topics: `windows-optimization`, `windows-10`, `tiny10`, `system-optimization`, `performance-tuning`, `cpu-tuning`, `power-management`, `memory-management`, `windows-internals`, `winforms`, `dotnet`, `csharp`.

## Roadmap
- Safe reversible startup application manager.
- Service dependency and trigger-start awareness (recommendations first, never blind disabling).
- Storage maintenance selected by SSD/HDD type and Windows-supported maintenance APIs.
- Better sensor support for thermal and throttling-aware decisions.
- Repeatable one-variable performance experiments with rollback on regressions.
- Optional local AI explanation/planning layer, with explicit approval before any system change.
