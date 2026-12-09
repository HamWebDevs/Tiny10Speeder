# Developing Tiny10Speeder

Tiny10Speeder is an experimental Windows optimisation engine. Contributions should deepen its understanding and control of Windows subsystems, not add cosmetic tweak counts.

## Build
- Windows 10 x64
- .NET 8 SDK

```powershell
dotnet restore .\Tiny10Speeder\Tiny10Speeder.csproj
dotnet build .\Tiny10Speeder\Tiny10Speeder.csproj -c Release
```

## Engineering principles
- Prefer documented Windows APIs and supported configuration interfaces.
- Detect hardware and OS capabilities before applying settings.
- Back up persistent settings and provide a reliable restore path.
- Treat unsupported settings as unsupported, not as successful no-ops.
- Avoid bulk service disabling, security weakening and arbitrary registry folklore.
- Keep experimental low-level features isolated and explicitly opt-in.
- Measure performance changes under repeatable workloads; don't infer gains from idle CPU percentages.
- Core functionality should work locally without a cloud AI dependency.

## Testing
Test on a Windows 10 x64 VM first, then physical hardware. Include the CPU model, Windows build, firmware context and whether the image is modified. Test apply, reboot persistence and restore behaviour. Aggressive profiles must be checked for heat, stability and battery impact.
