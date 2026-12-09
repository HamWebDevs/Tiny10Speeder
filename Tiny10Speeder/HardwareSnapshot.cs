using Microsoft.Win32;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Tiny10Speeder;

internal sealed record HardwareSnapshot(
    string Processor,
    int LogicalProcessors,
    ulong TotalMemoryBytes,
    bool OnBattery,
    DriveType SystemDriveType)
{
    public string MemoryLabel => $"{TotalMemoryBytes / (1024d * 1024 * 1024):0.0} GB";
    public string Summary => $"{Processor} | {LogicalProcessors} logical processors | {MemoryLabel} RAM | {SystemDriveType} system drive";

    public static HardwareSnapshot Capture()
    {
        string processor = "Unknown processor";
        try
        {
            using RegistryKey? key = Registry.LocalMachine.OpenSubKey(
                @"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
            processor = key?.GetValue("ProcessorNameString")?.ToString()?.Trim() ?? processor;
        }
        catch { }

        var memory = new MemoryStatusEx { Length = (uint)Marshal.SizeOf<MemoryStatusEx>() };
        ulong totalMemory = GlobalMemoryStatusEx(ref memory) ? memory.TotalPhys : 0;

        bool onBattery = SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Offline;
        DriveType driveType = DriveType.Unknown;
        try
        {
            string root = Path.GetPathRoot(Environment.SystemDirectory) ?? "C:\\";
            driveType = new DriveInfo(root).DriveType;
        }
        catch { }

        return new HardwareSnapshot(processor, Environment.ProcessorCount,
            totalMemory, onBattery, driveType);
    }

    public string RecommendedProfile
    {
        get
        {
            if (OnBattery) return "Efficiency";
            if (TotalMemoryBytes > 0 && TotalMemoryBytes <= 6UL * 1024 * 1024 * 1024)
                return "Efficiency";
            if (LogicalProcessors <= 2) return "Balanced";
            if (LogicalProcessors >= 8 && TotalMemoryBytes >= 16UL * 1024 * 1024 * 1024)
                return "Responsiveness";
            return "Balanced";
        }
    }

    public string RecommendationReason
    {
        get
        {
            if (OnBattery) return "Running on battery: prioritising energy use.";
            if (TotalMemoryBytes > 0 && TotalMemoryBytes <= 6UL * 1024 * 1024 * 1024)
                return "Limited physical memory: favouring efficiency and lower sustained demand.";
            if (LogicalProcessors <= 2) return "Low core count detected: using a balanced policy rather than forcing maximum boost.";
            if (LogicalProcessors >= 8 && TotalMemoryBytes >= 16UL * 1024 * 1024 * 1024)
                return "High-capacity system detected: favouring responsiveness.";
            return "General-purpose hardware detected: using balanced processor policy.";
        }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MemoryStatusEx
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhys;
        public ulong AvailPhys;
        public ulong TotalPageFile;
        public ulong AvailPageFile;
        public ulong TotalVirtual;
        public ulong AvailVirtual;
        public ulong AvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx buffer);
}
