using System.Diagnostics;

namespace Tiny10Speeder;

internal static class StorageMaintenance
{
    public static string StartSystemDriveOptimisation()
    {
        string root = Path.GetPathRoot(Environment.SystemDirectory)
            ?? throw new InvalidOperationException("Could not identify the Windows system drive.");
        string drive = root.TrimEnd(Path.DirectorySeparatorChar);
        string defrag = Path.Combine(Environment.SystemDirectory, "defrag.exe");
        if (!File.Exists(defrag))
            throw new FileNotFoundException("Windows storage optimisation utility was not found.", defrag);

        var start = new ProcessStartInfo
        {
            FileName = defrag,
            Arguments = $"{drive} /O /U /V",
            UseShellExecute = true,
            Verb = "runas"
        };

        Process.Start(start);
        return $"Started Windows' native optimise operation for {drive}. The /O option lets Windows choose the appropriate operation for the drive type (including SSD retrim where supported). This may need time and administrator approval.";
    }
}
