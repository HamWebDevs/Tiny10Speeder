using Microsoft.Win32;
using System.Diagnostics;
using System.Drawing;

namespace Tiny10Speeder;

internal sealed class MainForm : Form
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string StartupValueName = "Tiny10Speeder";
    private readonly SystemOptimizer optimizer = new();
    private readonly Label statusLabel = new();
    private readonly NotifyIcon trayIcon;
    private readonly ContextMenuStrip trayMenu = new();
    private readonly ToolTip toolTip = new();
    private Button startupButton = null!;
    private bool allowExit;
    private readonly bool startHidden;
    private readonly bool applyStreamingOnStart;
    private readonly bool autoStreamingOnStart;
    private StreamingSessionMonitor? streamingMonitor;
    private bool autoStreamingEnabled;
    private bool streamingProfileActive;
    private MemoryPressureMonitor? memoryPressureMonitor;
    private bool memoryGuardEnabled;
    private Button memoryGuardButton = null!;
    private Button autoStreamingButton = null!;

    public MainForm(bool startInBackground = false, bool applyStreamingAtStartup = false, bool enableAutoStreaming = false)
    {
        startHidden = startInBackground;
        applyStreamingOnStart = applyStreamingAtStartup;
        autoStreamingOnStart = enableAutoStreaming;

        Text = "Tiny10Speeder";
        Width = 900;
        Height = 700;
        MinimumSize = new Size(780, 600);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(23, 26, 32);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 9.5f);

        trayMenu.Items.Add("Open Tiny10Speeder", null, (_, _) => ShowMainWindow());
        trayMenu.Items.Add("Apply Streaming / GeForce NOW mode", null, (_, _) => RunBackgroundAction());
        trayMenu.Items.Add("Toggle automatic Opera / GeForce NOW mode", null,
            (_, _) => SetAutomaticStreaming(!autoStreamingEnabled, persist: true));
        trayMenu.Items.Add("Toggle adaptive memory guard", null,
            (_, _) => SetMemoryGuard(!memoryGuardEnabled));
        trayMenu.Items.Add(new ToolStripSeparator());
        trayMenu.Items.Add("Exit Tiny10Speeder", null, (_, _) => ExitApplication());

        trayIcon = new NotifyIcon
        {
            Text = "Tiny10Speeder",
            Icon = SystemIcons.Application,
            ContextMenuStrip = trayMenu,
            Visible = true
        };
        trayIcon.DoubleClick += (_, _) => ShowMainWindow();

        BuildUi();
        RefreshStartupButton();
        FormClosing += HandleFormClosing;
        Shown += HandleFirstShow;
    }

    private void HandleFirstShow(object? sender, EventArgs e)
    {
        try
        {
            string? recovery = optimizer.RecoverInterruptedAutomaticStreamingSession();
            if (!string.IsNullOrWhiteSpace(recovery))
                SetStatus(recovery);
        }
        catch (Exception ex)
        {
            SetStatus("Interrupted streaming-session recovery will retry on the next launch: " + ex.Message);
        }

        SetMemoryGuard(true);

        if (autoStreamingOnStart)
            SetAutomaticStreaming(true, persist: false);

        if (startHidden)
        {
            if (applyStreamingOnStart && !autoStreamingOnStart)
            {
                try { SetStatus(optimizer.ApplyStreamingProfile()); }
                catch (Exception ex) { SetStatus("Background startup could not apply the profile: " + ex.Message); }
            }

            Hide();
            ShowInTaskbar = false;
        }
    }

    private void HandleFormClosing(object? sender, FormClosingEventArgs e)
    {
        if (!allowExit && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
            ShowInTaskbar = false;
            trayIcon.ShowBalloonTip(1800, "Tiny10Speeder is still running",
                "Right-click its tray icon to open it or exit.", ToolTipIcon.Info);
            return;
        }

        autoStreamingEnabled = false;
        memoryGuardEnabled = false;
        memoryPressureMonitor?.Dispose();
        memoryPressureMonitor = null;
        streamingMonitor?.Dispose();
        streamingMonitor = null;
        if (streamingProfileActive)
        {
            try
            {
                optimizer.RestoreOriginalPowerPlanOnly();
                optimizer.MarkAutomaticStreamingSession(false);
            }
            catch { /* Keep the recovery marker so the next launch can retry safely. */ }
            streamingProfileActive = false;
        }
        trayIcon.Visible = false;
        trayIcon.Dispose();
        trayMenu.Dispose();
        toolTip.Dispose();
    }

    private void ShowMainWindow()
    {
        Show();
        ShowInTaskbar = true;
        WindowState = FormWindowState.Normal;
        Activate();
    }

    private void ExitApplication()
    {
        allowExit = true;
        Close();
    }

    private void RunBackgroundAction()
    {
        try
        {
            SetStatus(optimizer.ApplyStreamingProfile());
            trayIcon.ShowBalloonTip(2200, "Tiny10Speeder",
                "Streaming / GeForce NOW power profile applied.", ToolTipIcon.Info);
        }
        catch (Exception ex)
        {
            SetStatus("Error: " + ex.Message);
            trayIcon.ShowBalloonTip(3000, "Tiny10Speeder could not apply the profile",
                ex.Message, ToolTipIcon.Error);
        }
    }

    private void BuildUi()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(20),
            ColumnCount = 1,
            RowCount = 4
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 105));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 55));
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

        var intro = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(34, 39, 47),
            Padding = new Padding(15)
        };
        var introText = new Label
        {
            Dock = DockStyle.Fill,
            ForeColor = Color.FromArgb(205, 215, 225),
            Text = "Practical Windows tuning for older PCs. Tiny10Speeder can sit quietly in the system tray. It does not run a constant monitor or background polling loop.",
            TextAlign = ContentAlignment.MiddleLeft
        };
        intro.Controls.Add(introText);
        root.Controls.Add(intro, 0, 1);

        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            AutoScroll = true,
            Padding = new Padding(2, 12, 2, 2)
        };
        root.Controls.Add(actions, 0, 2);

        actions.Controls.Add(MakeButton("Streaming & GeForce NOW mode", Color.FromArgb(30, 125, 95),
            () => SetStatus(optimizer.ApplyStreamingProfile()),
            "Prioritises Windows video playback quality and performance. Sets Wi-Fi adapter to maximum performance on AC power where supported."));

        actions.Controls.Add(MakeButton("Smart tune this PC", Color.FromArgb(30, 115, 85),
            () => SetStatus(optimizer.ApplySmartProfile())));

        autoStreamingButton = MakeButton("Automatic Opera / GeForce NOW mode: OFF", Color.FromArgb(65, 95, 125),
            () => SetAutomaticStreaming(!autoStreamingEnabled, persist: true),
            "Event-driven. Automatically applies the streaming profile only while Opera GX or GeForce NOW is the foreground app, then restores your original power plan when you leave.");
        actions.Controls.Add(autoStreamingButton);

        memoryGuardButton = MakeButton("Adaptive memory guard: ON", Color.FromArgb(30, 125, 95),
            () => SetMemoryGuard(!memoryGuardEnabled),
            "Listens for Windows low/high physical-memory notifications. It does not poll, kill processes or force-close tabs.");
        actions.Controls.Add(memoryGuardButton);

        actions.Controls.Add(MakeButton("Open Opera tab memory controls", Color.FromArgb(65, 95, 105),
            () => OpenOperaPage("opera://discards"),
            "Review inactive tabs and selectively discard one if appropriate. Avoid active media, uploads, calls and unsaved work."));

        actions.Controls.Add(MakeButton("Balanced CPU profile", Color.FromArgb(45, 105, 80),
            () => SetStatus(optimizer.ApplyCpuProfile(false))));

        actions.Controls.Add(MakeButton("Cooler / efficiency profile", Color.FromArgb(90, 95, 65),
            () => SetStatus(optimizer.ApplyCpuProfile(true))));

        actions.Controls.Add(MakeButton("Maximum responsiveness", Color.FromArgb(125, 85, 45),
            () => SetStatus(optimizer.ApplyResponsiveCpuProfile())));

        actions.Controls.Add(MakeButton("Reduce Windows visual effects", Color.FromArgb(55, 85, 115),
            () => SetStatus(optimizer.ApplyVisualOptimisations())));

        actions.Controls.Add(MakeButton("Manage user startup items", Color.FromArgb(55, 85, 115),
            () =>
            {
                using var manager = new StartupManagerForm();
                manager.ShowDialog(this);
            }));

        startupButton = MakeButton("Start with Windows (background)", Color.FromArgb(55, 105, 115),
            ToggleStartup,
            "Adds or removes only Tiny10Speeder's own current-user startup entry. When enabled, it starts hidden in the system tray.");

        actions.Controls.Add(startupButton);

        actions.Controls.Add(MakeButton("Optimise system drive", Color.FromArgb(90, 95, 65),
            () =>
            {
                var answer = MessageBox.Show(
                    "Run Windows' native drive optimisation for the Windows system drive? Windows chooses the correct operation for SSD or HDD. Administrator approval may be requested.",
                    "Confirm drive optimisation", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (answer == DialogResult.Yes)
                    SetStatus(StorageMaintenance.StartSystemDriveOptimisation());
            }));

        actions.Controls.Add(MakeButton("Clean old temporary files", Color.FromArgb(65, 75, 90),
            () =>
            {
                var answer = MessageBox.Show(
                    "Delete temporary files older than seven days? Locked files will be skipped.",
                    "Confirm cleanup", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (answer == DialogResult.Yes)
                    SetStatus($"Removed {optimizer.CleanOldTemporaryFiles(7)} temporary files.");
            }));

        actions.Controls.Add(MakeButton("Restore Windows-managed pagefile", Color.FromArgb(90, 95, 65),
            () =>
            {
                var answer = MessageBox.Show(
                    "Restore Windows automatic pagefile management? This requires administrator approval and a Windows restart. It does not set an arbitrary fixed size.",
                    "Confirm virtual memory change", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (answer == DialogResult.Yes)
                    SetStatus(WindowsMemoryMaintenance.RestoreSystemManagedPagefile());
            },
            "Useful if virtual memory was disabled or manually capped. Windows will manage pagefile sizing again."));

        actions.Controls.Add(MakeButton("Refresh Windows Start menu", Color.FromArgb(65, 75, 90),
            () =>
            {
                var answer = MessageBox.Show(
                    "Restart only the Windows Start menu host? The Start menu may close briefly and Windows will relaunch it the next time you open Start.",
                    "Refresh Start menu", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (answer == DialogResult.Yes)
                    SetStatus(ShellMaintenance.RefreshStartMenuHost());
            },
            "A targeted recovery for a stuck or sluggish Start menu host. It does not restart Explorer or close File Explorer windows."));

        actions.Controls.Add(MakeButton("Open Windows graphics settings", Color.FromArgb(65, 75, 90),
            () => OpenSettings("ms-settings:display-advancedgraphics")));

        actions.Controls.Add(MakeButton("Open Windows Game Mode settings", Color.FromArgb(65, 75, 90),
            () => OpenSettings("ms-settings:gaming-gamemode")));

        actions.Controls.Add(MakeButton("Opera GX background-tab sleep", Color.FromArgb(65, 95, 105),
            () => OpenOperaPage("opera://settings/userInterface"),
            "Opens Opera GX's interface settings. Check that Snooze inactive tabs to save memory is enabled, including the option to snooze tabs when system memory is high."));

        actions.Controls.Add(MakeButton("Opera GX Battery Saver", Color.FromArgb(65, 95, 105),
            () => OpenOperaPage("opera://settings/batterySaver"),
            "Opera's built-in background activity reduction: timer rescheduling, fewer background animations and reduced background-tab work."));

        actions.Controls.Add(MakeButton("Opera GX performance & memory controls", Color.FromArgb(65, 95, 105),
            () => OpenOperaPage("opera://settings/performance"),
            "Opens Chromium performance controls where exposed by this Opera GX build. Review Memory Saver and energy-saving options. Prefer automatic or moderate memory saving; test active video and GeForce NOW after changing settings."));

        actions.Controls.Add(MakeButton("Opera GX background apps", Color.FromArgb(65, 95, 105),
            () => OpenOperaPage("opera://settings/system"),
            "Review background-app behaviour after closing Opera. This does not disable background tabs while the browser is open."));

        actions.Controls.Add(MakeButton("Inspect Chromium tab lifecycle", Color.FromArgb(65, 95, 105),
            () => OpenOperaPage("opera://discards"),
            "Opens Chromium's tab lifecycle page. Inspect tab visibility, last activity, freezing and discard eligibility. Use its per-tab controls selectively; do not discard a tab with an upload, call, active media session or unsaved work."));

        actions.Controls.Add(MakeButton("Opera GX video acceleration settings", Color.FromArgb(65, 75, 90),
            OpenOperaSettings,
            "Opens Opera GX settings so you can enable graphics acceleration if the installed AMD driver supports it."));

        actions.Controls.Add(MakeButton("Check Opera GPU acceleration", Color.FromArgb(65, 75, 90),
            () => OpenOperaPage("opera://gpu"),
            "Opens Opera's GPU feature status and video-decode capability page. Look for Video Decode and the listed video acceleration profiles. This reports capability, not proof that a particular video is using the GPU."));

        actions.Controls.Add(MakeButton("Inspect active video decoder", Color.FromArgb(65, 75, 90),
            () => OpenOperaPage("opera://media-internals"),
            "Opens Chromium's media diagnostics. Start or resume a video first, then inspect its player entry for video_codec_name and video_decoder. A GPU/D3D11 decoder indicates a hardware path; a software decoder means the CPU is doing the decode."));

        actions.Controls.Add(MakeButton("Legacy Video Compatibility Engine", Color.FromArgb(30, 125, 95),
            () =>
            {
                using var engine = new VideoCompatibilityForm();
                engine.ShowDialog(this);
            },
            "Identifies the graphics adapter, matches known legacy codec capabilities, and provides a YouTube H.264 compatibility route plus decoder verification."));
        
        actions.Controls.Add(MakeButton("AMD legacy graphics drivers (official)", Color.FromArgb(65, 75, 90),
            () => OpenSettings("https://www.amd.com/en/support/downloads/drivers.html/processors/a-series/a6-series-apu-for-laptops/a6-4400m-with-radeon-hd-7520g.html"),
            "Official AMD support page for the A6-4400M / Radeon HD 7520G. AMD lists this hardware as legacy; do not install an unrelated newer Radeon package."));

        actions.Controls.Add(MakeButton("YouTube H.264 helper (optional)", Color.FromArgb(65, 75, 90),
            () => OpenSettings("https://chromewebstore.google.com/detail/h264ify/aleakchihdccplidncghkekgioiakgal?hl=en-GB"),
            "Optional extension. Can steer YouTube towards H.264, which this generation of Radeon graphics can decode in hardware when browser and driver support it."));

        actions.Controls.Add(MakeButton("Restore saved settings", Color.FromArgb(135, 65, 55),
            () =>
            {
                var answer = MessageBox.Show(
                    "Restore the original power plan and saved visual settings? This also removes the Tiny10Speeder custom power plan.",
                    "Confirm restore", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (answer == DialogResult.Yes)
                    SetStatus(optimizer.RestoreSavedSettings());
            }));

        statusLabel.Dock = DockStyle.Fill;
        statusLabel.Text = "Ready. Close the window to minimise Tiny10Speeder to the tray.";
        statusLabel.ForeColor = Color.FromArgb(130, 220, 160);
        statusLabel.TextAlign = ContentAlignment.MiddleLeft;
        root.Controls.Add(statusLabel, 0, 3);
    }

    private void SetAutomaticStreaming(bool enabled, bool persist)
    {
        if (enabled == autoStreamingEnabled)
            return;

        if (enabled)
        {
            // Recover the original plan if a previous run ended while a streaming profile was active.
            // The optimiser only restores when its own custom plan is currently active.
            try { optimizer.RestoreOriginalPowerPlanOnly(); }
            catch { /* Keep the companion available even if power-plan recovery is unavailable. */ }

            autoStreamingEnabled = true;
            streamingMonitor = new StreamingSessionMonitor(active =>
            {
                if (!IsDisposed && IsHandleCreated)
                {
                    try
                    {
                        BeginInvoke(new Action(() =>
                        {
                            if (autoStreamingEnabled)
                                HandleStreamingSession(active);
                        }));
                    }
                    catch { /* The form may be closing while Windows dispatches an event. */ }
                }
            });

            try
            {
                streamingMonitor.Start();
                SetStatus("Automatic Opera / GeForce NOW mode is active. No polling loop is running.");
            }
            catch (Exception ex)
            {
                streamingMonitor.Dispose();
                streamingMonitor = null;
                autoStreamingEnabled = false;
                SetStatus("Could not enable automatic Opera / GeForce NOW mode: " + ex.Message);
            }
        }
        else
        {
            autoStreamingEnabled = false;
            streamingMonitor?.Dispose();
            streamingMonitor = null;
            if (streamingProfileActive)
            {
                try
                {
                    SetStatus(optimizer.RestoreOriginalPowerPlanOnly());
                    optimizer.MarkAutomaticStreamingSession(false);
                }
                catch (Exception ex)
                {
                    SetStatus("Could not restore the original power plan. Recovery is saved for the next launch: " + ex.Message);
                }
                streamingProfileActive = false;
            }
            else
            {
                SetStatus("Automatic Opera / GeForce NOW mode disabled.");
            }
        }

        RefreshStartupButton();
        if (persist)
            UpdateStartupCommandIfEnabled();
    }

    private void HandleStreamingSession(bool active)
    {
        if (active == streamingProfileActive)
            return;

        try
        {
            if (active)
            {
                SetStatus(optimizer.ApplyStreamingProfile());
                // Persist only after the profile has been applied. If the process is terminated
                // after this point, the next launch knows that it must attempt a safe restore.
                optimizer.MarkAutomaticStreamingSession(true);
                streamingProfileActive = true;
                trayIcon.ShowBalloonTip(1600, "Tiny10Speeder",
                    "Streaming performance profile enabled.", ToolTipIcon.Info);
            }
            else
            {
                SetStatus(optimizer.RestoreOriginalPowerPlanOnly());
                optimizer.MarkAutomaticStreamingSession(false);
                streamingProfileActive = false;
                trayIcon.ShowBalloonTip(1200, "Tiny10Speeder",
                    "Original power plan restored.", ToolTipIcon.Info);
            }
        }
        catch (Exception ex)
        {
            SetStatus("Automatic profile switch failed: " + ex.Message);
            if (active)
            {
                // If profile application partially succeeded, attempt a guarded rollback.
                try
                {
                    optimizer.RestoreOriginalPowerPlanOnly();
                    optimizer.MarkAutomaticStreamingSession(false);
                }
                catch { /* Leave any persisted recovery marker intact if rollback also fails. */ }
                streamingProfileActive = false;
            }
            else
            {
                // Keep the active flag so a later focus transition can retry restoration.
                streamingProfileActive = true;
            }
        }
    }

    private void SetMemoryGuard(bool enabled)
    {
        if (enabled == memoryGuardEnabled && (enabled == (memoryPressureMonitor is not null)))
            return;

        if (!enabled)
        {
            memoryPressureMonitor?.Dispose();
            memoryPressureMonitor = null;
            memoryGuardEnabled = false;
            if (memoryGuardButton is not null)
            {
                memoryGuardButton.Text = "Adaptive memory guard: OFF";
                memoryGuardButton.BackColor = Color.FromArgb(65, 95, 125);
            }
            SetStatus("Adaptive memory guard disabled.");
            return;
        }

        try
        {
            memoryPressureMonitor?.Dispose();
            memoryPressureMonitor = new MemoryPressureMonitor(
                (low, snapshot) =>
                {
                    if (IsDisposed || !IsHandleCreated) return;
                    try { BeginInvoke(new Action(() => HandleMemoryPressureChanged(low, snapshot))); }
                    catch { /* Ignore window shutdown races. */ }
                },
                error =>
                {
                    if (IsDisposed || !IsHandleCreated) return;
                    try { BeginInvoke(new Action(() => HandleMemoryGuardError(error))); }
                    catch { /* Ignore window shutdown races. */ }
                });
            memoryPressureMonitor.Start();
            memoryGuardEnabled = true;
            if (memoryGuardButton is not null)
            {
                memoryGuardButton.Text = "Adaptive memory guard: ON";
                memoryGuardButton.BackColor = Color.FromArgb(30, 125, 95);
            }
            SetStatus("Adaptive memory guard active. Waiting on Windows notifications without polling.");
        }
        catch (Exception ex)
        {
            memoryPressureMonitor?.Dispose();
            memoryPressureMonitor = null;
            memoryGuardEnabled = false;
            if (memoryGuardButton is not null)
            {
                memoryGuardButton.Text = "Adaptive memory guard: UNAVAILABLE";
                memoryGuardButton.BackColor = Color.FromArgb(105, 75, 65);
            }
            SetStatus("Windows memory notifications are unavailable: " + ex.Message);
        }
    }

    private void HandleMemoryGuardError(string error)
    {
        memoryGuardEnabled = false;
        memoryGuardButton.Text = "Adaptive memory guard: UNAVAILABLE";
        memoryGuardButton.BackColor = Color.FromArgb(105, 75, 65);
        SetStatus("Adaptive memory guard stopped: " + error);
    }

    private void HandleMemoryPressureChanged(bool low, MemoryPressureSnapshot snapshot)
    {
        if (!memoryGuardEnabled) return;

        if (low)
        {
            string message = $"Windows reports low available physical memory. {snapshot.AvailablePhysicalMb:N0} MB available of {snapshot.TotalPhysicalMb:N0} MB; memory load {snapshot.MemoryLoadPercent}%. Review unused browser tabs or other apps.";
            SetStatus(message);
            trayIcon.ShowBalloonTip(5000, "Tiny10Speeder: memory pressure", message, ToolTipIcon.Warning);
        }
        else
        {
            string message = $"Windows reports that physical memory has recovered. {snapshot.AvailablePhysicalMb:N0} MB available; memory load {snapshot.MemoryLoadPercent}%.";
            SetStatus(message);
            trayIcon.ShowBalloonTip(3500, "Tiny10Speeder: memory recovered", message, ToolTipIcon.Info);
        }
    }

    private void UpdateStartupCommandIfEnabled()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true);
        if (key?.GetValue(StartupValueName) is null)
            return;

        string? executable = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(executable) || !File.Exists(executable))
            return;

        string arguments = autoStreamingEnabled ? " --auto-streaming" : "";
        key.SetValue(StartupValueName, $"\"{executable}\" --background{arguments}", RegistryValueKind.String);
    }

    private void ToggleStartup()
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath)!;
        object? existing = key.GetValue(StartupValueName);

        if (existing is not null)
        {
            key.DeleteValue(StartupValueName, false);
            SetStatus("Tiny10Speeder will no longer start automatically with Windows.");
        }
        else
        {
            string? executable = Environment.ProcessPath;
            if (string.IsNullOrWhiteSpace(executable) || !File.Exists(executable))
            {
                SetStatus("Could not locate the Tiny10Speeder executable. Run the published EXE before enabling startup.");
                return;
            }

            string arguments = autoStreamingEnabled ? " --auto-streaming" : "";
            key.SetValue(StartupValueName, $"\"{executable}\" --background{arguments}", RegistryValueKind.String);
            SetStatus(autoStreamingEnabled
                ? "Background startup enabled with automatic Opera / GeForce NOW mode."
                : "Background startup enabled. Tiny10Speeder will start quietly in the tray.");
        }

        RefreshStartupButton();
    }

    private void RefreshStartupButton()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false);
        bool enabled = key?.GetValue(StartupValueName) is not null;
        startupButton.Text = enabled
            ? "Disable background startup"
            : "Start with Windows (background)";
        startupButton.BackColor = enabled
            ? Color.FromArgb(105, 75, 65)
            : Color.FromArgb(55, 105, 115);
        if (memoryGuardButton is not null)
        {
            memoryGuardButton.Text = memoryGuardEnabled ? "Adaptive memory guard: ON" : "Adaptive memory guard: OFF";
            memoryGuardButton.BackColor = memoryGuardEnabled ? Color.FromArgb(30, 125, 95) : Color.FromArgb(65, 95, 125);
        }
        if (autoStreamingButton is not null)
        {
            autoStreamingButton.Text = autoStreamingEnabled
                ? "Automatic Opera / GeForce NOW mode: ON"
                : "Automatic Opera / GeForce NOW mode: OFF";
            autoStreamingButton.BackColor = autoStreamingEnabled
                ? Color.FromArgb(30, 125, 95)
                : Color.FromArgb(65, 95, 125);
        }
    }

    private Button MakeButton(string text, Color color, Action action, string? description = null)
    {
        var button = new Button
        {
            Text = text,
            Width = 255,
            Height = 48,
            BackColor = color,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Margin = new Padding(3, 5, 7, 7),
            Cursor = Cursors.Hand
        };
        if (!string.IsNullOrWhiteSpace(description))
            toolTip.SetToolTip(button, description);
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

    private static void OpenSettings(string uri)
    {
        Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true });
    }

    private void OpenOperaSettings() => OpenOperaPage("opera://settings/system");

    private void OpenOperaPage(string page)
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
            ArgumentList = { page },
            UseShellExecute = false
        });
        SetStatus("Opened Opera GX: " + page);
    }

    private void SetStatus(string text)
    {
        statusLabel.Text = text;
        statusLabel.Refresh();
    }
}
