# Tiny10Speeder

**A Windows performance investigation and reversible optimisation toolkit.**

Tiny10Speeder is designed for Windows 10 x64 systems, including older and resource-constrained PCs. Its first hardware test target is a Samsung NP355V5C (AMD A6-4400M, 8 GB RAM, Tiny10).

## v0.2 features

### Live monitoring
- Samples total CPU utilisation using Windows performance counters.
- Samples per-process CPU time over an interval and ranks active processes.
- Displays logical processor count and current process activity.

### Deep diagnostics (read-only)
- Captures privileged/kernel CPU time, interrupt time, interrupts/sec and DPC rate where Windows exposes those counters.
- Captures processor queue length, available memory and physical-disk activity/queue counters where available.
- Samples top CPU-consuming processes.
- Exports active power plan, verbose driver inventory and active kernel-driver service inventory.
- Exports a timestamped plain-text diagnostic report for bug reports, developer investigation and before/after testing.
- Missing counters are reported as unavailable rather than treated as zero.

### Reversible optimisation
- Creates a separate power plan and preserves the previously active plan.
- Offers a balanced profile (5% minimum, 100% maximum) and a cooler profile (5% minimum, 90% AC / 80% battery maximum).
- Reduces selected Windows visual effects and transparency settings, saving their previous registry values.
- Cleans files older than seven days from user and Windows temporary folders. Locked files and reparse-point directories are skipped.
- Restores the saved original power plan and visual settings.

### Convenience
- Opens Windows Startup Apps, Task Manager and Opera GX system settings.
- Self-contained x64 publish. The portable ZIP includes the EXE and any required publish files; .NET does not need to be installed separately.

## Build locally

Requirements:
- Windows 10 x64
- .NET 8 SDK

From the repository root:

```powershell
dotnet restore .\Tiny10Speeder\Tiny10Speeder.csproj
dotnet build .\Tiny10Speeder\Tiny10Speeder.csproj -c Release
dotnet publish .\Tiny10Speeder\Tiny10Speeder.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
```

The published executable is in:

`Tiny10Speeder\bin\Release\net8.0-windows\win-x64\publish\`

## Download

Every push to `main` and manual workflow run builds a portable ZIP in GitHub Actions. Open the repository's **Actions** tab, select the latest successful **Build Tiny10Speeder** run, then download the `Tiny10Speeder-win-x64` artifact. Extract it and run `Tiny10Speeder.exe` as administrator.

## Safety and interpretation

- Deep diagnostics are read-only. They do not disable drivers, services or security features.
- No kernel files, boot settings, driver binaries or CPU microcode are modified.
- Windows Defender and security protections are not disabled.
- No services are bulk-disabled.
- The original active power plan and selected registry values are saved before modifications.
- High privileged CPU time, interrupts or DPC activity are clues, not proof of a faulty driver. A proper follow-up investigation should use Windows Performance Recorder (WPR) and Windows Performance Analyzer (WPA) ETW traces.
- Process CPU percentages are sampled estimates, not a replacement for WPR/WPA.
- The cooler profile intentionally limits peak CPU performance and may reduce speed under load.
- Stripped Windows builds may lack some performance counters or tools. The report identifies unavailable counters.

## Roadmap

- WPR/ETW trace capture and trace-session management with explicit user consent.
- DPC/ISR attribution and driver-level latency investigation using supported Windows tracing tools.
- Startup impact history and reversible startup-item management.
- Thermal, frequency and throttling telemetry where hardware/firmware exposes reliable sensors.
- Before/after benchmark runs, CSV/JSON export and repeatable test profiles.
- Service recommendations based on dependencies and role, with explicit per-change backups and restore.
- Automated regression checks and hardware compatibility reports for contributors.

## Development principles

1. Diagnose before changing.
2. Prefer documented Windows APIs and supported tracing interfaces.
3. Make every system change explainable, logged and reversible.
4. Never promise a speed increase without a measurement.
5. Treat unsupported counters and unavailable sensors as unknown, not zero.
6. Keep security protections enabled.
