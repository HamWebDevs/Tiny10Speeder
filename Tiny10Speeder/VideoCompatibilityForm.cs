using System.Diagnostics;
using System.Drawing;

namespace Tiny10Speeder;

internal sealed class VideoCompatibilityForm : Form
{
    private readonly Label gpuLabel = new();
    private readonly RichTextBox details = new();

    private const string EnhancedH264ifyUrl =
        "https://chromewebstore.google.com/detail/enhanced-h264ify/omkfmpieigblcllmkgbflkikinpkodlk?hl=en-GB";

    public VideoCompatibilityForm()
    {
        Text = "Legacy Video Compatibility Engine";
        Width = 790;
        Height = 680;
        MinimumSize = new Size(700, 580);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.FromArgb(23, 26, 32);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 9.5f);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(20),
            ColumnCount = 1,
            RowCount = 4
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 74));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 112));
        Controls.Add(root);

        var heading = new Label
        {
            Text = "LEGACY VIDEO COMPATIBILITY",
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 17, FontStyle.Bold),
            ForeColor = Color.FromArgb(95, 225, 155),
            TextAlign = ContentAlignment.MiddleLeft
        };
        root.Controls.Add(heading, 0, 0);

        var gpuPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(34, 39, 47),
            Padding = new Padding(13)
        };
        gpuLabel.Dock = DockStyle.Fill;
        gpuLabel.ForeColor = Color.FromArgb(220, 228, 235);
        gpuLabel.Text = "Detecting graphics adapter…";
        gpuLabel.TextAlign = ContentAlignment.MiddleLeft;
        gpuPanel.Controls.Add(gpuLabel);
        root.Controls.Add(gpuPanel, 0, 1);

        details.Dock = DockStyle.Fill;
        details.ReadOnly = true;
        details.BorderStyle = BorderStyle.None;
        details.BackColor = Color.FromArgb(28, 32, 39);
        details.ForeColor = Color.FromArgb(215, 222, 230);
        details.Font = new Font("Segoe UI", 10f);
        details.DetectUrls = true;
        details.Text = BuildGenericProfile();
        root.Controls.Add(details, 0, 2);

        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            Padding = new Padding(0, 10, 0, 0)
        };
        root.Controls.Add(actions, 0, 3);

        actions.Controls.Add(MakeButton("YouTube H.264 compatibility", Color.FromArgb(30, 125, 95),
            () => OpenUrl(EnhancedH264ifyUrl),
            "Opens Enhanced h264ify. It can block VP8, VP9 and AV1 on YouTube so the site can choose H.264 where available. It does not affect other streaming sites."));

        actions.Controls.Add(MakeButton("Opera GPU capabilities", Color.FromArgb(65, 85, 110),
            () => OpenOperaPage("opera://gpu")));

        actions.Controls.Add(MakeButton("Active video decoder", Color.FromArgb(65, 85, 110),
            () => OpenOperaPage("opera://media-internals")));

        actions.Controls.Add(MakeButton("Opera graphics acceleration", Color.FromArgb(65, 85, 110),
            () => OpenOperaPage("opera://settings/system")));

        Shown += async (_, _) => await DetectGraphicsAdapterAsync();
    }

    private static string BuildGenericProfile() =>
        "HOW THIS ENGINE WORKS\n\n" +
        "The engine identifies the installed graphics adapter and matches known legacy hardware to a conservative codec profile. It does not install drivers, change browser flags, rewrite codec support or run in the background.\n\n" +
        "CODEC GUIDANCE\n" +
        "• H.264 / AVC: the preferred compatibility target for many older GPUs. Hardware decoding still depends on the exact GPU, driver, profile and browser path.\n" +
        "• VP8 / VP9 / AV1: do not assume these are hardware accelerated on older graphics. If unsupported by the GPU, decoding can fall back to the CPU.\n" +
        "• HEVC / H.265: not a safe compatibility assumption for this generation of hardware.\n\n" +
        "YOUTUBE PROFILE\n" +
        "Enhanced h264ify can ask YouTube to avoid selected codecs and prefer H.264. This is a site-specific compatibility workaround, not a system-wide codec installation. Reload YouTube tabs after changing its options.\n\n" +
        "VERIFY THE RESULT\n" +
        "1. Open a YouTube video and select Stats for nerds. Check that Codecs shows avc1.\n" +
        "2. Open Active video decoder while playback is running. Look for a hardware decoder such as D3D11VideoDecoder or MediaFoundationVideoDecoder. A software decoder means the CPU is doing the video decode.\n" +
        "3. If H.264 still uses software decoding, changing the YouTube codec alone will not fix it. Check Opera acceleration and the installed AMD driver.";

    private async Task DetectGraphicsAdapterAsync()
    {
        string? adapter = await Task.Run(ReadGraphicsAdapterName);
        if (IsDisposed)
            return;

        if (string.IsNullOrWhiteSpace(adapter))
        {
            gpuLabel.Text = "Graphics adapter: Windows did not return a readable adapter name. Showing general guidance.";
            details.Text = BuildGenericProfile();
            return;
        }

        gpuLabel.Text = "Detected graphics adapter: " + adapter;
        if (adapter.Contains("Radeon HD 7520G", StringComparison.OrdinalIgnoreCase) ||
            adapter.Contains("A6-4400M", StringComparison.OrdinalIgnoreCase))
        {
            details.Text = BuildAmd7520GProfile(adapter);
        }
        else if (adapter.Contains("Microsoft Basic Display", StringComparison.OrdinalIgnoreCase))
        {
            details.Text = BuildGenericProfile() +
                "\n\nNOTE: Windows is using Microsoft Basic Display Adapter. Hardware video decoding may be unavailable until the correct compatible graphics driver is installed.";
        }
        else
        {
            details.Text = BuildGenericProfile() +
                "\n\nNo built-in legacy profile matches this adapter. The engine will not guess its hardware codec support. Use Opera GPU capabilities and Active video decoder to confirm the real decode path.";
        }
    }

    private static string? ReadGraphicsAdapterName()
    {
        try
        {
            var start = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            start.ArgumentList.Add("-NoProfile");
            start.ArgumentList.Add("-NonInteractive");
            start.ArgumentList.Add("-Command");
            start.ArgumentList.Add("(Get-CimInstance -ClassName Win32_VideoController | Select-Object -ExpandProperty Name) -join ' | '");

            using Process? process = Process.Start(start);
            if (process is null)
                return null;

            if (!process.WaitForExit(4000))
            {
                process.Kill(entireProcessTree: true);
                return null;
            }

            string output = process.StandardOutput.ReadToEnd();
            return string.IsNullOrWhiteSpace(output) ? null : output.Trim();
        }
        catch
        {
            return null;
        }
    }

    private static string BuildAmd7520GProfile(string adapter) =>
        "MATCHED LEGACY PROFILE: AMD A6-4400M / RADEON HD 7520G\n" +
        "Adapter reported by Windows: " + adapter + "\n\n" +
        "BEST COMPATIBILITY TARGET: H.264 / AVC\n" +
        "This Radeon generation has an older UVD video engine with hardware decode support for H.264/AVC and several legacy formats. H.264 is the sensible first choice for browser video, subject to the driver and browser actually selecting the hardware decoder.\n\n" +
        "LEGACY HARDWARE DECODE FORMATS\n" +
        "• H.264 / AVC: supported by the UVD generation in this APU.\n" +
        "• VC-1 and MPEG-2: legacy decode formats supported by this generation.\n" +
        "• MPEG-4 Part 2: legacy support depends on the specific profile and software path.\n\n" +
        "DO NOT EXPECT FIXED-FUNCTION DECODE FOR\n" +
        "• VP9, AV1 or HEVC / H.265. These are not supported by the Radeon HD 7520G's UVD hardware. A browser may still play them using CPU software decoding, with a potentially heavy load on this dual-core APU.\n\n" +
        "RECOMMENDED ROUTE\n" +
        "1. Keep Opera GX graphics acceleration enabled if it is stable.\n" +
        "2. Use Enhanced h264ify on YouTube to block VP8 / VP9 / AV1 and prefer H.264. YouTube only, not Netflix or other DRM services.\n" +
        "3. Prefer 720p or 1080p H.264 at 30fps where available. H.264 60fps can still be demanding and may not be offered for every video.\n" +
        "4. Verify the actual decoder during playback. A codec label of avc1 confirms H.264, but only the decoder entry confirms whether the GPU is doing the work.\n\n" +
        "LIMITS\n" +
        "This engine does not add new hardware blocks, patch AMD driver files, bypass DRM or transcode protected streams. Codec forcing can reduce available resolutions or cause playback issues on some videos. Disable the extension or unblock codecs if a video stops playing.";

    private static Button MakeButton(string text, Color color, Action action, string? description = null)
    {
        var button = new Button
        {
            Text = text,
            Width = 225,
            Height = 42,
            BackColor = color,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Margin = new Padding(3, 4, 7, 4),
            Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderSize = 0;
        if (!string.IsNullOrWhiteSpace(description))
            new ToolTip().SetToolTip(button, description);
        button.Click += (_, _) =>
        {
            try { action(); }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Video compatibility engine",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        };
        return button;
    }

    private static void OpenUrl(string url) =>
        Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });

    private static void OpenOperaPage(string page)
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
            throw new FileNotFoundException("Opera GX was not found in its standard install folders.");

        Process.Start(new ProcessStartInfo(opera)
        {
            ArgumentList = { page },
            UseShellExecute = false
        });
    }
}
