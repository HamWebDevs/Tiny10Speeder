using System.Diagnostics;

namespace Tiny10Speeder;

internal static class ShellMaintenance
{
    public static string RefreshStartMenuHost()
    {
        Process[] hosts = Process.GetProcessesByName("StartMenuExperienceHost");
        if (hosts.Length == 0)
            return "The Windows Start menu host is not currently running. Windows will create it when Start is next opened.";

        int stopped = 0;
        foreach (Process host in hosts)
        {
            using (host)
            {
                try
                {
                    host.Kill();
                    host.WaitForExit(3000);
                    stopped++;
                }
                catch
                {
                    // Protected or already-exited shell processes are left alone.
                }
            }
        }

        return stopped > 0
            ? "Refreshed the Windows Start menu host. Windows will relaunch it automatically the next time you open Start."
            : "Windows did not allow the Start menu host to be restarted. No other shell processes were changed.";
    }
}
