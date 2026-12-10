using System.Diagnostics;

namespace Tiny10Speeder;

internal sealed class MainForm : Form
{
    private readonly SystemOptimizer optimizer = new();
    private readonly Label cpuLabel = new();
    private readonly Label statusLabel = new();
    private readonly Label contextLabel = new();
    private readonly WindowsInternalsMonitor internalsMonitor = new();
    private readonly AdaptiveOptimizationEngine adaptiveGovernor = new();
    private readonly PerformanceBenchmarker benchmarker = new();
    private readonly ServiceStartupAdvisor serviceAdvisor = new();
    private readonly System.Windows.Forms.Timer adaptiveTimer = new() { Interval = 30000 };
    private bool adaptiveEnabled;
    private Button? adaptiveButton;
    private readonly DataGridView processGrid = new();
    private readonly PerformanceCounter? totalCpu;
    private readonly System.Windows.Forms.Timer refreshTimer = new() { Interval = 4000 };
    private bool refreshing;

    public MainForm()
    {
        Text = "Tiny10Speeder";
        Width = 900;
        Height = 690;
        MinimumSize = new Size(780, 580);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(23, 26, 32);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 9.5f);

        try
        {
            totalCpu = new PerformanceCounter("Processor", "% Processor Time", "_Total");
            _ = totalCpu.NextValue();
        }
        catch
        {
            totalCpu = null;
        }

        BuildUi();
        Shown += async (_, _) => await RefreshCpuAsync();
        refreshTimer.Tick += async (_, _) => await RefreshCpuAsync();
        refreshTimer.Start();
        adaptiveTimer.Tick += (_, _) =>
        {
            if (adaptiveEnabled) SetStatus(adaptiveGovernor.EvaluateAndApply(optimizer));
        };
        FormClosed += (_, _) =>
        {
            refreshTimer.Stop();
            adaptiveTimer.Stop();
            totalCpu?.Dispose();
            internalsMonitor.Dispose();
        };
    }

    private void BuildUi()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(20),
            ColumnCount = 1,
            RowCount = 5
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 75));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 150));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 35));
        Controls.Add(root);

        var heading = new Label
        {
            Text = "TINY10SPEEDER",
            Font = new Font("Segoe UI", 23, FontStyle.Bold),
            ForeColor = Color.FromArgb(95, 225, 155),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };
        root.Controls.Add(heading, 0, 0);

        var cpuPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(34, 39, 47), Padding = new Padding(14) };
        cpuLabel.Text = "CPU: sampling...";
        cpuLabel.Font = new Font("Segoe UI", 20, FontStyle.Bold);
        cpuLabel.ForeColor = Color.FromArgb(255, 205, 105);
        cpuLabel.Dock = DockStyle.Fill;
        contextLabel.Dock = DockStyle.Bottom;
        contextLabel.Height = 44;
        contextLabel.ForeColor = Color.FromArgb(165, 185, 200);
        contextLabel.Text = "Memory, CPU performance and storage latency sampling...";
        cpuPanel.Controls.Add(contextLabel);
        cpuPanel.Controls.Add(cpuLabel);
        root.Controls.Add(cpuPanel, 0, 1);

        var processPanel = new Panel { Dock = DockStyle.Fill };
        var processTitle = new Label
        {
            Text = "PROCESS CPU USAGE  |  sampled over a short interval",
            Dock = DockStyle.Top,
            Height = 28,
            ForeColor = Color.Silver
        };
        processPanel.Controls.Add(processTitle);

        processGrid.Dock = DockStyle.Fill;
        processGrid.ReadOnly = true;
        processGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        processGrid.MultiSelect = false;
        processGrid.AllowUserToAddRows = false;
        processGrid.AllowUserToDeleteRows = false;
        processGrid.RowHeadersVisible = false;
        processGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        processGrid.BackgroundColor = Color.FromArgb(29, 33, 40);
        processGrid.BorderStyle = BorderStyle.None;
        processGrid.EnableHeadersVisualStyles = false;
        processGrid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(48, 55, 65);
        processGrid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        processGrid.DefaultCellStyle.BackColor = Color.FromArgb(29, 33, 40);
        processGrid.DefaultCellStyle.ForeColor = Color.White;
        processGrid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(55, 85, 75);
        processGrid.DefaultCellStyle.SelectionForeColor = Color.White;
        processGrid.Columns.Add("name", "Process");
        processGrid.Columns.Add("cpu", "CPU % of total capacity");
        processGrid.Columns.Add("pid", "PID");
        processPanel.Controls.Add(processGrid);
        root.Controls.Add(processPanel, 0, 2);

        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            AutoScroll = true
        };
        root.Controls.Add(actions, 0, 3);

        actions.Controls.Add(MakeButton("Refresh CPU now", Color.FromArgb(55, 85, 115),
            async () => await RefreshCpuAsync()));

        actions.Controls.Add(MakeButton("Power-throttle selected process", Color.FromArgb(75, 90, 125),
            () => SetSelectedProcessPowerMode(true)));

        actions.Controls.Add(MakeButton("Restore process power mode", Color.FromArgb(65, 75, 90),
            () => SetSelectedProcessPowerMode(false)));

        adaptiveButton = MakeButton("Enable adaptive governor", Color.FromArgb(30, 125, 95),
            ToggleAdaptiveGovernor);
        actions.Controls.Add(adaptiveButton);

        actions.Controls.Add(MakeButton("Smart tune this PC", Color.FromArgb(30, 125, 95),
            () => SetStatus(optimizer.ApplySmartProfile())));

        actions.Controls.Add(MakeButton("Balanced CPU profile", Color.FromArgb(30, 115, 75),
            () => SetStatus(optimizer.ApplyCpuProfile(false))));

        actions.Controls.Add(MakeButton("Cooler / efficiency profile", Color.FromArgb(90, 95, 65),
            () => SetStatus(optimizer.ApplyCpuProfile(true))));

        actions.Controls.Add(MakeButton("Maximum responsiveness", Color.FromArgb(125, 85, 45),
            () => SetStatus(optimizer.ApplyResponsiveCpuProfile())));

        actions.Controls.Add(MakeButton("Reduce Windows visual effects", Color.FromArgb(55, 85, 115),
            () => SetStatus(optimizer.ApplyVisualOptimisations())));

        actions.Controls.Add(MakeButton("Clean temp files older than 7 days", Color.FromArgb(65, 75, 90),
            () =>
            {
                var answer = MessageBox.Show(
                    "Delete temporary files older than seven days? Locked files will be skipped.",
                    "Confirm cleanup", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (answer == DialogResult.Yes)
                    SetStatus($"Removed {optimizer.CleanOldTemporaryFiles(7)} temporary files.");
            }));

        actions.Controls.Add(MakeButton("Restore saved settings", Color.FromArgb(135, 65, 55),
            () =>
            {
                var answer = MessageBox.Show(
                    "Restore the original power plan and saved visual settings?",
                    "Confirm restore", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (answer == DialogResult.Yes)
                    SetStatus(optimizer.RestoreSavedSettings());
            }));

        actions.Controls.Add(MakeButton("Manage user startup items", Color.FromArgb(55, 85, 115),
            () =>
            {
                using var manager = new StartupManagerForm();
                manager.ShowDialog(this);
            }));

        actions.Controls.Add(MakeButton("Service startup advisor (read-only)", Color.FromArgb(65, 75, 90),
            async () =>
            {
                SetStatus("Reviewing Windows service startup configuration...");
                string summary = await Task.Run(() => serviceAdvisor.GetSummary());
                SetStatus(summary);
                MessageBox.Show(summary, "Service startup advisor", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }));

        actions.Controls.Add(MakeButton("Optimise system drive", Color.FromArgb(90, 95, 65),
            () =>
            {
                var answer = MessageBox.Show(
                    "Run Windows' native drive optimisation for the Windows system drive? Windows chooses the correct operation for SSD or HDD. Administrator approval may be requested.",
                    "Confirm drive optimisation", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (answer == DialogResult.Yes)
                    SetStatus(StorageMaintenance.StartSystemDriveOptimisation());
            }));

        actions.Controls.Add(MakeButton("Run CPU / memory benchmark", Color.FromArgb(75, 90, 125),
            async () =>
            {
                SetStatus("Running short CPU and memory benchmark. Keep the laptop plugged in and avoid other heavy work for a fair comparison...");
                string result = await Task.Run(() => benchmarker.Run());
                SetStatus(result);
                MessageBox.Show(result, "Tiny10Speeder benchmark", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }));

        actions.Controls.Add(MakeButton("Open Startup Apps", Color.FromArgb(65, 75, 90),
            () => Process.Start(new ProcessStartInfo("ms-settings:startupapps") { UseShellExecute = true })));

        actions.Controls.Add(MakeButton("Open Task Manager", Color.FromArgb(65, 75, 90),
            () => Process.Start(new ProcessStartInfo("taskmgr.exe") { UseShellExecute = true })));

        actions.Controls.Add(MakeButton("Open Opera GX settings", Color.FromArgb(65, 75, 90),
            OpenOperaSettings));

        statusLabel.Dock = DockStyle.Fill;
        statusLabel.Text = "Ready. CPU sampling starts automatically.";
        statusLabel.ForeColor = Color.FromArgb(130, 220, 160);
        statusLabel.TextAlign = ContentAlignment.MiddleLeft;
        root.Controls.Add(statusLabel, 0, 4);
    }

    private Button MakeButton(string text, Color color, Action action)
    {
        var button = new Button
        {
            Text = text,
            Width = 245,
            Height = 42,
            BackColor = color,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Margin = new Padding(3, 5, 7, 5),
            Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderSize = 0;
        button.Click += (_, _) =>
        {
            try { action(); }
            catch (Exception ex)
            {
                SetStatus("Error: " + ex.Message);
                MessageBox.Show(ex.Message, "Tiny10Speeder",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        };
        return button;
    }

    private async Task RefreshCpuAsync()
    {
        if (refreshing)
            return;

        refreshing = true;
        try
        {
            float? systemCpu = null;
            if (totalCpu is not null)
            {
                await Task.Delay(700);
                try { systemCpu = totalCpu.NextValue(); }
                catch { }
            }

            var before = new Dictionary<int, TimeSpan>();
            foreach (Process p in Process.GetProcesses())
            {
                try { before[p.Id] = p.TotalProcessorTime; }
                catch { }
                finally { p.Dispose(); }
            }

            const int sampleMilliseconds = 900;
            await Task.Delay(sampleMilliseconds);

            var rows = new List<(string Name, double Cpu, int Pid)>();
            foreach (Process p in Process.GetProcesses())
            {
                try
                {
                    if (before.TryGetValue(p.Id, out TimeSpan oldCpu))
                    {
                        double cpuSeconds = (p.TotalProcessorTime - oldCpu).TotalSeconds;
                        double percent = cpuSeconds / (sampleMilliseconds / 1000.0) /
                                         Environment.ProcessorCount * 100.0;
                        if (percent >= 0.1)
                            rows.Add((p.ProcessName, percent, p.Id));
                    }
                }
                catch { }
                finally { p.Dispose(); }
            }

            processGrid.Rows.Clear();
            foreach (var row in rows.OrderByDescending(x => x.Cpu).Take(18))
                processGrid.Rows.Add(row.Name, row.Cpu.ToString("0.0"), row.Pid);

            cpuLabel.Text = systemCpu.HasValue
                ? $"TOTAL CPU: {systemCpu.Value:0}%     |     {Environment.ProcessorCount} logical processors"
                : $"Process sampling active     |     {Environment.ProcessorCount} logical processors";

            MemorySnapshot memory = MemorySnapshot.Capture();
            contextLabel.Text = $"{memory.Summary}    |    {internalsMonitor.CaptureSummary()}";
        }
        finally
        {
            refreshing = false;
        }
    }

    private void ToggleAdaptiveGovernor()
    {
        adaptiveEnabled = !adaptiveEnabled;
        if (adaptiveButton is not null)
            adaptiveButton.Text = adaptiveEnabled ? "Disable adaptive governor" : "Enable adaptive governor";
        if (adaptiveEnabled)
        {
            adaptiveGovernor.Reset();
            adaptiveTimer.Start();
            SetStatus("Adaptive governor enabled. It checks power state and memory context every 30 seconds, with a five-minute stability window.");
        }
        else
        {
            adaptiveTimer.Stop();
            SetStatus("Adaptive governor disabled. The current power profile is left unchanged.");
        }
    }

    private void SetSelectedProcessPowerMode(bool enabled)
    {
        if (processGrid.SelectedRows.Count == 0 ||
            !int.TryParse(processGrid.SelectedRows[0].Cells["pid"].Value?.ToString(), out int pid))
        {
            SetStatus("Select a process row first.");
            return;
        }

        string result = ProcessPowerTuner.SetEfficiencyMode(pid, enabled);
        SetStatus(result);
    }

    private void OpenOperaSettings()
    {
        string[] paths =
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Programs", "Opera GX", "opera.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                "Opera GX", "launcher.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                "Opera GX", "launcher.exe")
        };

        string? opera = paths.FirstOrDefault(File.Exists);
        if (opera is null)
        {
            SetStatus("Opera GX was not found in its standard install folders.");
            return;
        }

        Process.Start(new ProcessStartInfo(opera)
        {
            ArgumentList = { "opera://settings/system" },
            UseShellExecute = false
        });
        SetStatus("Opened Opera GX system settings.");
    }

    private void SetStatus(string text)
    {
        statusLabel.Text = text;
        statusLabel.Refresh();
    }
}