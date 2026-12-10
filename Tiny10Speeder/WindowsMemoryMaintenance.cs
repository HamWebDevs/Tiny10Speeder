using System.Diagnostics;

namespace Tiny10Speeder;

internal static class WindowsMemoryMaintenance
{
    public static string RestoreSystemManagedPagefile()
    {
        const string script = "$cs = Get-CimInstance -ClassName Win32_ComputerSystem; " +
            "if (-not $cs.AutomaticManagedPagefile) { " +
            "Set-CimInstance -InputObject $cs -Property @{ AutomaticManagedPagefile = $true } | Out-Null; " +
            "} ; Write-Output 'System-managed pagefile is enabled. Restart Windows to apply the configuration.'";

        var start = new ProcessStartInfo
        {
            FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "WindowsPowerShell", "v1.0", "powershell.exe"),
            UseShellExecute = true,
            Verb = "runas"
        };
        start.ArgumentList.Add("-NoProfile");
        start.ArgumentList.Add("-NonInteractive");
        start.ArgumentList.Add("-ExecutionPolicy");
        start.ArgumentList.Add("Bypass");
        start.ArgumentList.Add("-Command");
        start.ArgumentList.Add(script);

        Process.Start(start);
        return "Requested Windows-managed virtual memory. Approve the administrator prompt, then restart Windows. This restores Windows' automatic pagefile sizing rather than applying a guessed fixed size.";
    }
}
