using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Tiny10Speeder;

internal sealed class CpuDiagnosticsForm : Form
{
    private readonly Label summary = new();
    private readonly ListView processes = new();
    private readonly Button sampleButton = new();
    private bool sampling;

    public CpuDiagnosticsForm()
    {
        Text = "CPU forensics";
        Width = 760;
        Height = 560;
        MinimumSize = new Size(650, 420);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.FromArgb(23, 26, 32);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 9.5f);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(16),
            ColumnCount = 1,
            RowCount = 3
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(layout);

        sampleButton.Text = "Take 2-second CPU sample";
        sampleButton.Dock = DockStyle.Fill;
        sampleButton.Height = 42;
        sampleButton.BackColor = Color.FromArgb(30, 125, 95);
        sampleButton.ForeColor = Color.White;
        sampleButton.FlatStyle = FlatStyle.Flat;
        sampleButton.FlatAppearance.BorderSize = 0;
        sampleButton.Click += async (_, _) => await TakeSample();
        layout.Controls.Add(sampleButton, 0, 0);

        summary.Dock = DockStyle.Fill;
        summary.TextAlign = ContentAlignment.MiddleLeft;
        summary.ForeColor = Color.FromArgb(180, 220, 195);
        summary.Text = "Takes a short, on-demand sample. Nothing is continuously polled or logged.";
        layout.Controls.Add(summary, 0, 1);

        processes.Dock = DockStyle.Fill;
        processes.View = View.Details;
        processes.FullRowSelect = true;
        processes.GridLines = true;
        processes.BackColor = Color.FromArgb(34, 39, 47);
        processes.ForeColor = Color.White;
        processes.Columns.Add("Process", 260);
        processes.Columns.Add("PID", 80);
        processes.Columns.Add("CPU %", 90);
        processes.Columns.Add("CPU time gained", 140);
        layout.Controls.Add(processes, 0, 2);
    }

    private async Task TakeSample()
    {
        if (sampling) return;
        sampling = true;
        sampleButton.Enabled = false;
        sampleButton.Text = "Sampling...";
        processes.Items.Clear();

        try
        {
            CpuTimes before = ReadCpuTimes();
            Dictionary<int, ProcessSample> first = CaptureProcesses();
            var watch = Stopwatch.StartNew();
            await Task.Delay(2000);
            watch.Stop();

            CpuTimes after = ReadCpuTimes();
            Dictionary<int, ProcessSample> second = CaptureProcesses();
            double elapsed = watch.Elapsed.TotalSeconds;
            ulong total = after.Total - before.Total;
            ulong kernel = after.Kernel - before.Kernel;
            ulong user = after.User - before.User;
            ulong idle = after.Idle - before.Idle;
            int cpuCount = Math.Max(1, Environment.ProcessorCount);

            double totalPercent = total == 0 ? 0 : 100d * (total - Math.Min(total, idle)) / total;
            double kernelBusy = total == 0 ? 0 : 100d * (kernel - Math.Min(kernel, idle)) / total;
            double userPercent = total == 0 ? 0 : 100d * user / total;

            summary.Text =
                $"Total CPU: {totalPercent:0.0}%    User: {userPercent:0.0}%    Kernel (excluding idle): {kernelBusy:0.0}%    " +
                $"Logical CPUs: {cpuCount}    Sample: {elapsed:0.00}s\r\n" +
                "Top processes below are machine-normalised. Short-lived processes may escape a sample.";

            var rows = new List<(string Name, int Pid, double Cpu, double Seconds)>();
            foreach (var pair in second)
            {
                if (!first.TryGetValue(pair.Key, out ProcessSample old)) continue;
                long delta = pair.Value.CpuTicks - old.CpuTicks;
                if (delta < 0) continue;
                double seconds = delta / (double)Stopwatch.Frequency;
                double cpu = elapsed <= 0 ? 0 : seconds / (elapsed * cpuCount) * 100d;
                if (cpu >= 0.1)
                    rows.Add((pair.Value.Name, pair.Key, cpu, seconds));
            }

            foreach (var row in rows.OrderByDescending(x => x.Cpu).Take(20))
            {
                var item = new ListViewItem(row.Name);
                item.SubItems.Add(row.Pid.ToString());
                item.SubItems.Add(row.Cpu.ToString("0.0"));
                item.SubItems.Add(row.Seconds.ToString("0.00") + " s");
                processes.Items.Add(item);
            }

            if (rows.Count == 0)
                processes.Items.Add(new ListViewItem("No process exceeded 0.1% during this sample."));

            if (totalPercent > 30 && rows.Sum(x => x.Cpu) < totalPercent * 0.5)
                summary.Text += "\r\nA large share of CPU time is not explained by the sampled user processes. Investigate drivers, interrupts, DPCs or system activity.";
        }
        catch (Exception ex)
        {
            summary.Text = "Sampling failed: " + ex.Message;
        }
        finally
        {
            sampling = false;
            sampleButton.Enabled = true;
            sampleButton.Text = "Take 2-second CPU sample";
        }
    }

    private static Dictionary<int, ProcessSample> CaptureProcesses()
    {
        var result = new Dictionary<int, ProcessSample>();
        foreach (Process process in Process.GetProcesses())
        {
            using (process)
            {
                try
                {
                    result[process.Id] = new ProcessSample(
                        process.ProcessName,
                        process.TotalProcessorTime.Ticks * Stopwatch.Frequency / TimeSpan.TicksPerSecond);
                }
                catch
                {
                    // Processes can exit or deny access during a sample.
                }
            }
        }
        return result;
    }

    private static CpuTimes ReadCpuTimes()
    {
        if (!GetSystemTimes(out FileTime idle, out FileTime kernel, out FileTime user))
            throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());

        ulong idleValue = idle.Value;
        ulong kernelValue = kernel.Value;
        ulong userValue = user.Value;
        return new CpuTimes(idleValue, kernelValue, userValue);
    }

    private readonly record struct ProcessSample(string Name, long CpuTicks);
    private readonly record struct CpuTimes(ulong Idle, ulong Kernel, ulong User)
    {
        public ulong Total => Kernel + User;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FileTime
    {
        public uint Low;
        public uint High;
        public readonly ulong Value => ((ulong)High << 32) | Low;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemTimes(out FileTime idleTime, out FileTime kernelTime, out FileTime userTime);
}
