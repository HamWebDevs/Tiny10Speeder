# Tiny10Speeder

A Windows 10 utility focused on finding persistent CPU usage and applying a small set of reversible optimisations. Initial target: Samsung NP355V5C, AMD A6-4400M, 8 GB RAM, Tiny10.

## Current features

- Samples total CPU utilisation using the Windows performance counter.
- Samples per-process CPU time over an interval and ranks active processes.
- Creates a separate power plan, preserving the previously active plan.
- Offers a balanced profile (5% minimum, 100% maximum) and a cooler profile (5% minimum, 90% AC / 80% battery maximum).
- Reduces selected Windows visual effects and transparency settings, saving their previous registry values.
- Cleans files older than seven days from user and Windows temporary folders. Locked files and reparse-point directories are skipped.
- Opens Windows startup settings, Task Manager and Opera GX system settings.
- Restores the saved original power plan and visual settings.

## Build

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

The application manifest requests administrator elevation because power-plan and Windows-wide operations may require it.

## Safety

- No kernel files, boot settings, driver binaries or CPU microcode are modified.
- Windows Defender and security protections are not disabled.
- No services are bulk-disabled.
- The original active power plan and selected registry values are saved before modifications.
- Process CPU percentages are sampled estimates, not a replacement for Windows Performance Recorder/Analyzer.
- The cooler profile intentionally limits peak CPU performance and may reduce speed under load.

## Important

An idle CPU reading near 80% is not a normal tuning problem to solve by blindly disabling services. Use the process list first. If total CPU is high but the process list does not account for it, the next investigation should target kernel time, DPC/interrupt activity, drivers, thermal throttling and Windows performance counters.

This project is an early development release. Build and test on the target laptop before relying on it.
