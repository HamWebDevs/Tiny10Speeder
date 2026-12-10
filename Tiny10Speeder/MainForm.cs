using System.Diagnostics;

namespace Tiny10Speeder;

internal sealed class MainForm : Form
{
    private readonly SystemOptimizer optimizer = new();
    private readonly Label statusLabel = new();

    public MainForm()
    {
        Text = "Tiny10Speeder";
        Width = 900;
        Height = 700;
        MinimumSize = new Size(780, 600);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(23, 26, 32);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 9.5f);
        BuildUi();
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
            Text = "Practical Windows tuning for older PCs. Choose a mode, apply a reversible change, and get back to watching. No background monitor, telemetry dashboard or report exports.",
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

        actions.Controls.Add(MakeButton("Open Windows graphics settings", Color.FromArgb(65, 75, 90),
            () => OpenSettings("ms-settings:display-advancedgraphics")));

        actions.Controls.Add(MakeButton("Open Windows Game Mode settings", Color.FromArgb(65, 75, 90),
            () => OpenSettings("ms-settings:gaming-gamemode")));

        actions.Controls.Add(MakeButton("Opera GX video acceleration settings", Color.FromArgb(65, 75, 90),
            OpenOperaSettings,
            "Opens Opera GX settings so you can enable graphics acceleration if the installed AMD driver supports it."));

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
        statusLabel.Text = "Ready. Choose a tuning mode above.";
        statusLabel.ForeColor = Color.FromArgb(130, 220, 160);
        statusLabel.TextAlign = ContentAlignment.MiddleLeft;
        root.Controls.Add(statusLabel, 0, 3);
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
            new ToolTip().SetToolTip(button, description);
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
