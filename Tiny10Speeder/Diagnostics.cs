using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace Tiny10Speeder;

internal sealed class Diagnostics
{
    public string CreateReport()
    {
        var report = new StringBuilder();
        report.AppendLine("TINY10SPEEDER DEEP DIAGNOSTIC REPORT");
        report.AppendLine(new string('=', 58));
        report.AppendLine($"Generated (local): {DateTimeOffset.Now:O}");
        report.AppendLine();

        AddSection(report, "SYSTEM", () =>
        {
            report.AppendLine($"Computer: {Environment.MachineName}");
            report.AppendLine($"OS: {Environment.OSVersion}");
            report.AppendLine($"64-bit OS: {Environment.Is64BitOperatingSystem}");
            report.AppendLine($"64-bit process: {Environment.Is64BitProcess}");
            report.AppendLine($"Logical processors: {Environment.ProcessorCount}");
            report.AppendLine($"Runtime: {Environment.Version}");
            report.AppendLine($"System directory: {Environment.SystemDirectory}");
            report.AppendLine($"Uptime: {TimeSpan.FromMilliseconds(Environment.TickCount64):dd\\:hh\\:mm\\:ss}");
        });

        AddSection(report, "LIVE PERFORMANCE COUNTERS (1 SECOND SAMPLE)", () =>
        {
            AddCounter(report, "Processor", "% Processor Time", "_Total");
            AddCounter(report, "Processor", "% Privileged Time", "_Total");
            AddCounter(report, "Processor", "% Interrupt Time", "_Total");
            AddCounter(report, "Processor", "Interrupts/sec", "_Total");
            AddCounter(report, "Processor", "DPC Rate", "_Total");
            AddCounter(report, "System", "Processor Queue Length", null);
            AddCounter(report, "Memory", "Available MBytes", null);
            AddCounter(report, "PhysicalDisk", "Avg. Disk Queue Length", "_Total");
            AddCounter(report, "PhysicalDisk", "% Disk Time", "_Total");
        });

        AddSection(report, "TOP CPU PROCESSES (SHORT SAMPLE)", () =>
        {
            var before = new Dictionary<int, TimeSpan>();
            foreach (Process process in Process.GetProcesses())
            {
                try { before[process.Id] = process.TotalProcessorTime; }
                catch { }
                finally { process.Dispose(); }
            }

            Thread.Sleep(1100);
            var rows = new List<(string Name, int Pid, double Cpu)>();
            foreach (Process process in Process.GetProcesses())
            {
                try
                {
                    if (before.TryGetValue(process.Id, out TimeSpan old))
                    {
                        double cpu = (process.TotalProcessorTime - old).TotalMilliseconds /
                                     1100d / Environment.ProcessorCount * 100d;
                        if (cpu >= 0.1) rows.Add((process.ProcessName, process.Id, cpu));
                    }
                }
                catch { }
                finally { process.Dispose(); }
            }

            foreach (var row in rows.OrderByDescending(x => x.Cpu).Take(25))
                report.AppendLine($"{row.Cpu,6:0.0}%  PID {row.Pid,-7} {row.Name}");
            if (rows.Count == 0) report.AppendLine("No measurable process CPU activity in sample.");
        });

        AddSection(report, "ACTIVE POWER PLAN", () =>
            report.AppendLine(RunCommand("powercfg.exe", "/getactivescheme", 5000)));

        AddSection(report, "DEVICE DRIVER INVENTORY (DRIVERQUERY)", () =>
            report.AppendLine(RunCommand("driverquery.exe", "/fo csv /v", 15000)));

        AddSection(report, "RUNNING KERNEL DRIVER SERVICES (SC QUERY)", () =>
            report.AppendLine(RunCommand("sc.exe", "query type= driver state= active", 10000)));

        report.AppendLine();
        report.AppendLine("INTERPRETATION NOTES");
        report.AppendLine("- High privileged time can indicate kernel-mode workload, but is not proof of a faulty driver.");
        report.AppendLine("- High interrupt/DPC activity warrants a deeper ETW/WPR trace and driver investigation.");
        report.AppendLine("- Performance counters can be unavailable or disabled on stripped Windows images.");
        report.AppendLine("- This report is read-only. It does not change services, drivers, registry or boot settings.");
        report.AppendLine("- Process CPU values are sampled estimates and may miss short bursts.");
        return report.ToString();
    }

    private static void AddCounter(StringBuilder report, string category, string counter, string? instance)
    {
        try
        {
            using var value = new PerformanceCounter(category, counter, instance ?? "");
            _ = value.NextValue();
            Thread.Sleep(1000);
            float reading = value.NextValue();
            report.AppendLine($"{category} / {counter}: {reading.ToString("0.00", CultureInfo.InvariantCulture)}");
        }
        catch (Exception ex)
        {
            report.AppendLine($"{category} / {counter}: unavailable ({ex.GetType().Name})");
        }
    }

    private static void AddSection(StringBuilder report, string title, Action action)
    {
        report.AppendLine();
        report.AppendLine($"[{title}]");
        report.AppendLine(new string('-', Math.Min(title.Length + 2, 58)));
        try { action(); }
        catch (Exception ex) { report.AppendLine($"Section error: {ex.Message}"); }
    }

    private static string RunCommand(string executable, string arguments, int timeoutMs)
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = Path.Combine(Environment.SystemDirectory, executable),
                Arguments = arguments,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            }
        };

        process.Start();
        Task<string> stdout = process.StandardOutput.ReadToEndAsync();
        Task<string> stderr = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(timeoutMs))
        {
            try { process.Kill(true); } catch { }
            return $"Command timed out after {timeoutMs} ms.";
        }

        Task.WaitAll(stdout, stderr);
        string output = stdout.Result;
        if (!string.IsNullOrWhiteSpace(stderr.Result))
            output += Environment.NewLine + "STDERR: " + stderr.Result;
        return string.IsNullOrWhiteSpace(output) ? "(No output)" : output;
    }
}
