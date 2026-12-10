using Microsoft.Win32;
using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Tiny10Speeder;

internal sealed class SystemOptimizer
{
    private const string ProcessorGroup = "54533251-82be-4824-96c1-47b60b740d00";
    private const string MinProcessor = "893dee8e-2bef-41e0-89c6-b55d0929964c";
    private const string MaxProcessor = "bc5038f7-23e0-4960-96da-33abaf5935ec";
    private const string CoreParkingMin = "0cc5b647-c1df-4637-891a-dec35c318583";
    private const string EnergyPreference = "36687f9e-e3a5-4dbf-b1dc-15eb381c6863";
    private const string ProcessorBoostMode = "be337238-0d82-4146-a960-4f3749d470c7";
    private const string MultimediaGroup = "9596fb26-9850-41fd-ac3e-f7c3c00afd4b";
    private const string VideoPlaybackQualityBias = "10778347-1370-4ee0-8bbd-33bdacaade49";
    private const string WhenPlayingVideo = "34c7b99f-9a6d-4b3c-8dc7-b6693b78cef4";
    private const string WirelessAdapterGroup = "19cbb8fa-5279-450e-9fac-8a3d5fedd0c1";
    private const string WirelessPowerSavingMode = "12bbebe6-58d6-4636-95bb-3217ef867c1a";
    private const string PcieGroup = "501a4d13-42af-4429-9fd1-a8218c268e20";
    private const string PcieLinkState = "ee12f906-d277-404b-b6da-e5fa1a576df5";
    private const string UsbGroup = "2a737441-1930-4402-8d77-b2bebba308a3";
    private const string UsbSelectiveSuspend = "48e6b7a6-50f5-4782-a5d4-53bb8f07e226";
    private const string VisualPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects";
    private const string PersonalizePath = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    private readonly string dataDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Tiny10Speeder");
    private string BackupPath => Path.Combine(dataDir, "settings-backup.json");

    private SettingsBackup backup = new();

    public SystemOptimizer()
    {
        Directory.CreateDirectory(dataDir);

        // Migrate backups created by earlier elevated builds from ProgramData.
        string legacyBackup = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "Tiny10Speeder", "settings-backup.json");
        if (!File.Exists(BackupPath) && File.Exists(legacyBackup))
        {
            try { File.Copy(legacyBackup, BackupPath, false); }
            catch { /* If migration is blocked, keep running without changing the old backup. */ }
        }

        if (File.Exists(BackupPath))
        {
            try
            {
                backup = JsonSerializer.Deserialize<SettingsBackup>(
                    File.ReadAllText(BackupPath)) ?? new SettingsBackup();
            }
            catch
            {
                backup = new SettingsBackup();
            }
        }
    }

    public string ApplySmartProfile()
    {
        HardwareSnapshot hardware = HardwareSnapshot.Capture();
        string result = hardware.RecommendedProfile switch
        {
            "Efficiency" => ApplyCpuProfile(true),
            "Responsiveness" => ApplyResponsiveCpuProfile(),
            _ => ApplyCpuProfile(false)
        };

        return $"Smart profile: {hardware.RecommendedProfile}. {hardware.RecommendationReason} {result} Hardware: {hardware.Summary}";
    }

    public string ApplyCpuProfile(bool cooler)
    {
        string plan = GetOrCreateCustomPlan();
        int maxAc = cooler ? 90 : 100;
        int maxDc = cooler ? 80 : 100;
        int epp = cooler ? 65 : 25;
        int boost = 3; // Efficient Enabled. Unsupported firmware settings are safely skipped.
        int parkedMinimum = cooler ? 0 : 25;

        SetProcessorValue(plan, "/setacvalueindex", MinProcessor, 5);
        SetProcessorValue(plan, "/setacvalueindex", MaxProcessor, maxAc);
        SetProcessorValue(plan, "/setdcvalueindex", MinProcessor, 5);
        SetProcessorValue(plan, "/setdcvalueindex", MaxProcessor, maxDc);
        TrySetProcessorValue(plan, "/setacvalueindex", EnergyPreference, epp);
        TrySetProcessorValue(plan, "/setdcvalueindex", EnergyPreference, Math.Min(100, epp + 15));
        TrySetProcessorValue(plan, "/setacvalueindex", ProcessorBoostMode, boost);
        TrySetProcessorValue(plan, "/setdcvalueindex", ProcessorBoostMode, cooler ? 3 : 4);
        TrySetProcessorValue(plan, "/setacvalueindex", CoreParkingMin, parkedMinimum);
        TrySetProcessorValue(plan, "/setdcvalueindex", CoreParkingMin, 0);

        RunPowerCfg("/setactive", plan);
        return cooler
            ? "Efficiency profile applied. Lower boost preference, relaxed core parking and 90% AC / 80% battery CPU ceiling. Unsupported CPU controls were skipped."
            : "Balanced profile applied. Efficient boost, moderate energy preference and controlled core parking. Unsupported CPU controls were skipped.";
    }

    public string ApplyResponsiveCpuProfile()
    {
        string plan = GetOrCreateCustomPlan();
        SetProcessorValue(plan, "/setacvalueindex", MinProcessor, 5);
        SetProcessorValue(plan, "/setacvalueindex", MaxProcessor, 100);
        SetProcessorValue(plan, "/setdcvalueindex", MinProcessor, 5);
        SetProcessorValue(plan, "/setdcvalueindex", MaxProcessor, 100);
        TrySetProcessorValue(plan, "/setacvalueindex", EnergyPreference, 0);
        TrySetProcessorValue(plan, "/setdcvalueindex", EnergyPreference, 10);
        TrySetProcessorValue(plan, "/setacvalueindex", ProcessorBoostMode, 2);
        TrySetProcessorValue(plan, "/setdcvalueindex", ProcessorBoostMode, 2);
        TrySetProcessorValue(plan, "/setacvalueindex", CoreParkingMin, 100);
        TrySetProcessorValue(plan, "/setdcvalueindex", CoreParkingMin, 100);
        RunPowerCfg("/setactive", plan);
        return "Maximum responsiveness profile applied. Requests minimum energy preference, aggressive boost and unparked cores where the CPU and firmware support them. Higher heat, fan noise and battery use are possible.";
    }

    private string GetOrCreateCustomPlan()
    {
        EnsureOriginalPowerPlanSaved();
        if (string.IsNullOrWhiteSpace(backup.CustomPowerScheme))
        {
            string active = ExtractGuid(RunPowerCfg("/getactivescheme"));
            backup.CustomPowerScheme = ExtractGuid(RunPowerCfg("/duplicatescheme", active));
            SaveBackup();
        }

        string plan = backup.CustomPowerScheme!;
        RunPowerCfg("/changename", plan, "Tiny10Speeder Custom Profile",
            "Created by Tiny10Speeder. Original plan is preserved.");
        return plan;
    }

    private void TrySetProcessorValue(string plan, string mode, string setting, int value)
    {
        try { SetProcessorValue(plan, mode, setting, value); }
        catch { /* Some CPUs, firmware and Windows builds do not expose every setting. */ }
    }

    private void SetProcessorValue(string plan, string mode, string setting, int value)
    {
        RunPowerCfg(mode, plan, ProcessorGroup, setting, value.ToString());
    }

    private void EnsureOriginalPowerPlanSaved()
    {
        if (!string.IsNullOrWhiteSpace(backup.OriginalPowerScheme))
            return;

        backup.OriginalPowerScheme = ExtractGuid(
            RunPowerCfg("/getactivescheme"));
        SaveBackup();
    }

    public string ApplyStreamingProfile()
    {
        string plan = GetOrCreateCustomPlan();
        int applied = 0;

        // Prefer smooth playback and video quality on both AC and battery.
        if (TrySetPowerValue(plan, "/setacvalueindex", MultimediaGroup, VideoPlaybackQualityBias, 1)) applied++;
        if (TrySetPowerValue(plan, "/setdcvalueindex", MultimediaGroup, VideoPlaybackQualityBias, 1)) applied++;
        if (TrySetPowerValue(plan, "/setacvalueindex", MultimediaGroup, WhenPlayingVideo, 0)) applied++;
        if (TrySetPowerValue(plan, "/setdcvalueindex", MultimediaGroup, WhenPlayingVideo, 0)) applied++;

        // Keep the older dual-core APU ready to respond without forcing maximum clocks.
        // These changes affect AC power only; battery processor policy is preserved.
        if (TrySetPowerValue(plan, "/setacvalueindex", ProcessorGroup, EnergyPreference, 10)) applied++;
        if (TrySetPowerValue(plan, "/setacvalueindex", ProcessorGroup, ProcessorBoostMode, 3)) applied++;
        if (TrySetPowerValue(plan, "/setacvalueindex", ProcessorGroup, CoreParkingMin, 100)) applied++;

        // Reduce AC-only device wake/power-state transitions during a streaming session.
        // This can help avoid USB controller sleep for a gamepad and PCIe link wake latency.
        if (TrySetPowerValue(plan, "/setacvalueindex", PcieGroup, PcieLinkState, 0)) applied++;
        if (TrySetPowerValue(plan, "/setacvalueindex", UsbGroup, UsbSelectiveSuspend, 0)) applied++;

        // On mains power, avoid Wi-Fi adapter power-saving transitions during cloud streaming.
        // Battery policy is deliberately left as copied from the user's original plan.
        if (TrySetPowerValue(plan, "/setacvalueindex", WirelessAdapterGroup, WirelessPowerSavingMode, 0))
            applied++;

        RunPowerCfg("/setactive", plan);
        return $"Streaming session profile applied: {applied}/10 supported settings. Video quality, efficient CPU boost response, AC-only PCIe/USB wake behaviour and Wi-Fi performance are tuned where the device exposes them. Battery processor, USB, PCIe and Wi-Fi policies remain unchanged.";
    }

    private bool TrySetPowerValue(string plan, string mode, string subgroup, string setting, int value)
    {
        try
        {
            RunPowerCfg(mode, plan, subgroup, setting, value.ToString());
            return true;
        }
        catch
        {
            // Some Tiny10 images and wireless drivers do not expose every optional setting.
            return false;
        }
    }

    public string RestoreOriginalPowerPlanOnly()
    {
        if (string.IsNullOrWhiteSpace(backup.OriginalPowerScheme) ||
            string.IsNullOrWhiteSpace(backup.CustomPowerScheme))
            return "No Tiny10Speeder session plan was captured; nothing was changed.";

        string active = ExtractGuid(RunPowerCfg("/getactivescheme"));
        if (!string.Equals(active, backup.CustomPowerScheme, StringComparison.OrdinalIgnoreCase))
            return "The active power plan was changed outside Tiny10Speeder; it was left untouched.";
        if (string.Equals(active, backup.OriginalPowerScheme, StringComparison.OrdinalIgnoreCase))
            return "Original power plan is already active.";

        RunPowerCfg("/setactive", backup.OriginalPowerScheme);
        return "Original power plan restored after the streaming session.";
    }

    public string? RecoverInterruptedAutomaticStreamingSession()
    {
        if (!backup.AutomaticStreamingSessionActive)
            return null;

        // RestoreOriginalPowerPlanOnly verifies that our own custom plan is still active.
        // If the user selected another plan after the crash, it is deliberately left alone.
        string result = RestoreOriginalPowerPlanOnly();
        backup.AutomaticStreamingSessionActive = false;
        SaveBackup();
        return "Recovered an interrupted automatic streaming session. " + result;
    }

    public void MarkAutomaticStreamingSession(bool active)
    {
        backup.AutomaticStreamingSessionActive = active;
        SaveBackup();
    }

    public string ApplyVisualOptimisations()
    {
        SaveRegistryBackupIfNeeded();

        using (var key = Registry.CurrentUser.CreateSubKey(VisualPath))
            key!.SetValue("VisualFXSetting", 2, RegistryValueKind.DWord);

        using (var key = Registry.CurrentUser.CreateSubKey(PersonalizePath))
            key!.SetValue("EnableTransparency", 0, RegistryValueKind.DWord);

        return "Windows visual effects preference and transparency reduced. Sign out or restart Explorer if needed.";
    }

    private void SaveRegistryBackupIfNeeded()
    {
        if (backup.RegistryCaptured)
            return;

        backup.VisualFx = ReadDword(Registry.CurrentUser, VisualPath, "VisualFXSetting");
        backup.Transparency = ReadDword(Registry.CurrentUser, PersonalizePath, "EnableTransparency");
        backup.RegistryCaptured = true;
        SaveBackup();
    }

    public string RestoreSavedSettings()
    {
        if (backup.OriginalPowerScheme is null && !backup.RegistryCaptured)
            return "No Tiny10Speeder backup was found.";

        if (backup.OriginalPowerScheme is not null)
        {
            RunPowerCfg("/setactive", backup.OriginalPowerScheme);

            if (backup.CustomPowerScheme is not null)
            {
                try { RunPowerCfg("/delete", backup.CustomPowerScheme); }
                catch { /* Original plan has already been restored. */ }
            }
        }

        if (backup.RegistryCaptured)
        {
            RestoreDword(Registry.CurrentUser, VisualPath, "VisualFXSetting", backup.VisualFx);
            RestoreDword(Registry.CurrentUser, PersonalizePath, "EnableTransparency", backup.Transparency);
        }

        backup = new SettingsBackup();
        SaveBackup();
        return "Saved original power and visual settings restored.";
    }

    public long CleanOldTemporaryFiles(int ageDays)
    {
        DateTime cutoff = DateTime.Now.AddDays(-ageDays);
        string userTemp = Path.GetTempPath();
        string windowsTemp = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp");

        return CleanDirectory(userTemp, cutoff) + CleanDirectory(windowsTemp, cutoff);
    }

    private static long CleanDirectory(string path, DateTime cutoff)
    {
        if (!Directory.Exists(path))
            return 0;

        long removed = 0;

        try
        {
            var root = new DirectoryInfo(path);
            if ((root.Attributes & FileAttributes.ReparsePoint) != 0)
                return 0;

            foreach (FileInfo file in root.GetFiles())
            {
                try
                {
                    if (file.LastWriteTime < cutoff &&
                        (file.Attributes & FileAttributes.ReparsePoint) == 0)
                    {
                        file.Delete();
                        removed++;
                    }
                }
                catch { /* In-use and protected files are skipped. */ }
            }

            foreach (DirectoryInfo child in root.GetDirectories())
            {
                try
                {
                    if ((child.Attributes & FileAttributes.ReparsePoint) == 0)
                        removed += CleanDirectory(child.FullName, cutoff);
                }
                catch { /* Protected folders are skipped. */ }
            }
        }
        catch { /* Unavailable folders are skipped. */ }

        return removed;
    }

    private static int? ReadDword(RegistryKey root, string path, string name)
    {
        using RegistryKey? key = root.OpenSubKey(path, false);
        object? value = key?.GetValue(name);
        return value is null ? null : Convert.ToInt32(value);
    }

    private static void RestoreDword(RegistryKey root, string path, string name, int? value)
    {
        using RegistryKey key = root.CreateSubKey(path)!;
        if (value.HasValue)
            key.SetValue(name, value.Value, RegistryValueKind.DWord);
        else
            key.DeleteValue(name, false);
    }

    private static string RunPowerCfg(params string[] args)
    {
        var info = new ProcessStartInfo
        {
            FileName = Path.Combine(Environment.SystemDirectory, "powercfg.exe"),
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        foreach (string arg in args)
            info.ArgumentList.Add(arg);

        using Process process = Process.Start(info)
            ?? throw new InvalidOperationException("Could not start powercfg.exe.");

        string stdout = process.StandardOutput.ReadToEnd();
        string stderr = process.StandardError.ReadToEnd();
        process.WaitForExit();

        if (process.ExitCode != 0)
            throw new InvalidOperationException(
                string.IsNullOrWhiteSpace(stderr) ? stdout : stderr);

        return stdout;
    }

    private static string ExtractGuid(string text)
    {
        Match match = Regex.Match(text,
            @"[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}");

        if (!match.Success)
            throw new InvalidOperationException("Could not read the power scheme GUID.");

        return match.Value;
    }

    private void SaveBackup()
    {
        Directory.CreateDirectory(dataDir);
        string temporaryPath = BackupPath + ".tmp";
        string json = JsonSerializer.Serialize(backup,
            new JsonSerializerOptions { WriteIndented = true });

        try
        {
            File.WriteAllText(temporaryPath, json);
            File.Move(temporaryPath, BackupPath, true);
        }
        finally
        {
            try
            {
                if (File.Exists(temporaryPath))
                    File.Delete(temporaryPath);
            }
            catch { /* A stale temporary backup is harmless; the previous backup remains intact. */ }
        }
    }

    private sealed class SettingsBackup
    {
        public string? OriginalPowerScheme { get; set; }
        public string? CustomPowerScheme { get; set; }
        public bool AutomaticStreamingSessionActive { get; set; }
        public bool RegistryCaptured { get; set; }
        public int? VisualFx { get; set; }
        public int? Transparency { get; set; }
    }
}