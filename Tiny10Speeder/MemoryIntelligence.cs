using System.Runtime.InteropServices;

namespace Tiny10Speeder;

internal sealed record MemorySnapshot(
    ulong TotalBytes,
    ulong AvailableBytes,
    uint LoadPercent,
    string Pressure,
    string Recommendation)
{
    public string Summary =>
        $"RAM {LoadPercent}% used ({AvailableBytes / 1024d / 1024 / 1024:0.0} GB available) | {Pressure} pressure";

    public static MemorySnapshot Capture()
    {
        var status = new MemoryStatusEx { Length = (uint)Marshal.SizeOf<MemoryStatusEx>() };
        if (!GlobalMemoryStatusEx(ref status) || status.TotalPhys == 0)
            return new MemorySnapshot(0, 0, 0, "Unknown", "Windows did not return physical-memory status.");

        double availableRatio = (double)status.AvailPhys / status.TotalPhys;
        string pressure = availableRatio switch
        {
            <= 0.05 => "Critical",
            <= 0.10 => "High",
            <= 0.20 => "Moderate",
            _ => "Low"
        };

        string recommendation = pressure switch
        {
            "Critical" => "Close memory-heavy applications; avoid cache-clearing utilities.",
            "High" => "Check the largest working sets and reduce unnecessary background apps.",
            "Moderate" => "Keep an eye on concurrent apps; Windows memory management is still in control.",
            _ => "No memory intervention recommended."
        };

        return new MemorySnapshot(status.TotalPhys, status.AvailPhys, status.MemoryLoad,
            pressure, recommendation);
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
