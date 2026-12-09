# Tiny10Speeder

**A deep Windows optimisation engine for older and modern PCs.**

Tiny10Speeder is built to go beyond one-click debloat scripts and generic tweak collections. It focuses on processor power policy, Windows configuration, hardware-aware tuning and reversible changes. The first real-world target is an older Samsung NP355V5C (AMD A6-4400M, 8 GB RAM, Tiny10), but the architecture is intended to grow across Windows 10 x64 hardware.

This is an experimental personal project. It is not currently positioned as a public release. The code may be useful to other developers and Windows tinkerers, and can be built upon if it is eventually open-sourced.

## Current capabilities

### Processor and power tuning
- Creates a separate Tiny10Speeder power plan rather than overwriting the user's original plan.
- Detects processor model, logical processor count, installed RAM, system-drive type and AC/battery state.
- Smart Tune selects an efficiency, balanced or responsiveness profile using hardware and power context.
- Balanced profile configures processor minimum/maximum state, energy performance preference (EPP), efficient boost preference and core-parking policy where supported.
- Efficiency profile favours lower energy preference, relaxed parking and configurable CPU ceilings.
- Maximum responsiveness profile requests aggressive boost, minimum EPP and unparked cores where supported.
- Unsupported processor/firmware settings are skipped rather than treated as universal.
- Original power plan is retained and can be restored.

### Windows configuration
- Reduces selected Windows visual effects and transparency settings with backups.
- Cleans old temporary files while skipping locked files and reparse points.
- Restores saved visual settings and the original power plan.

### Live activity view
- Displays total CPU activity and sampled per-process CPU consumption.
- Opens Task Manager and Windows Startup Apps for deeper manual control.

## Build

Requirements:
- Windows 10 x64
- .NET 8 SDK

```powershell
dotnet restore .\Tiny10Speeder\Tiny10Speeder.csproj
dotnet build .\Tiny10Speeder\Tiny10Speeder.csproj -c Release
dotnet publish .\Tiny10Speeder\Tiny10Speeder.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
```

The self-contained executable is in:

`Tiny10Speeder\bin\Release\net8.0-windows\win-x64\publish\`

GitHub Actions builds a portable ZIP on pushes and manual workflow runs. Download it from the latest successful run's Artifacts section.

## Design principles

1. Tune the actual Windows subsystem rather than applying cosmetic tweak lists.
2. Preserve original settings and provide a restore path.
3. Detect unsupported settings and hardware capabilities.
4. Never disable security protections or blindly disable services.
5. Do not promise a speed increase without repeatable measurements.
6. Prefer documented Windows interfaces. Experimental low-level features must be isolated and opt-in.
7. Keep the app useful offline and avoid requiring a cloud AI service for core functionality.

## Planned deep-engine work

- Hardware capability discovery and adaptive profiles.
- Startup item control with safe disable/restore.
- Service dependency and trigger-start awareness.
- Memory pressure and standby-cache policy controls, only where evidence supports a benefit.
- Storage optimisation based on SSD/HDD detection and Windows maintenance APIs.
- Windows scheduler and foreground responsiveness tuning.
- Thermal and throttling-aware profile adaptation where reliable sensor data is available.
- A controlled experiment engine: change one variable, run a repeatable workload, compare results, roll back regressions.
- Optional local AI assistant for explaining settings and generating proposed tuning plans, with explicit approval before changes.

## Safety

Aggressive profiles can increase temperature, fan noise and power consumption. Performance settings vary by CPU, firmware and Windows edition. Unsupported settings are not forced. Tiny10Speeder does not modify kernel binaries, boot files, microcode, security protections or driver binaries.
