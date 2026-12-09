# Contributing to Tiny10Speeder

Thanks for helping test Tiny10Speeder. The project is intended to diagnose first and make only explainable, reversible changes.

## Before opening an issue

1. State your Windows edition, version/build and whether it is a modified image (Tiny10, Atlas, etc.).
2. Include CPU model, RAM amount, storage type and relevant device model.
3. Describe the symptom, when it occurs and whether it is reproducible.
4. Use **Export deep diagnostics** and attach the report after reviewing it for usernames, computer names or other information you do not want to share.
5. Include the exact Tiny10Speeder version and whether it was run elevated.

Never attach passwords, product keys, personal documents or raw memory dumps.

## Development setup

- Windows 10 x64
- .NET 8 SDK
- Git

Build:

```powershell
dotnet restore .\Tiny10Speeder\Tiny10Speeder.csproj
dotnet build .\Tiny10Speeder\Tiny10Speeder.csproj -c Release
```

Publish a portable executable:

```powershell
dotnet publish .\Tiny10Speeder\Tiny10Speeder.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
```

## Change requirements

- Prefer documented Windows APIs and supported diagnostics interfaces.
- Keep diagnostic collection read-only unless the user explicitly starts an operation.
- Back up every setting before changing it.
- Provide a restore path for every persistent modification.
- Do not disable Defender, Windows Update, security mitigations or arbitrary driver/service groups.
- Do not report unavailable telemetry as zero.
- Include failure handling for stripped Windows images and unsupported hardware.
- Explain how a change can be verified and rolled back.

## Hardware testing

Test on a clean Windows 10 x64 VM where possible, then on physical hardware. Record before/after measurements using the same workload and sampling duration. Do not claim a performance improvement from a single idle reading.
