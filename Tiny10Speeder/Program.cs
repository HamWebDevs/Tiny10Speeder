namespace Tiny10Speeder;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        bool background = args.Contains("--background", StringComparer.OrdinalIgnoreCase);
        bool applyStreaming = args.Contains("--apply-streaming", StringComparer.OrdinalIgnoreCase);
        bool autoStreaming = args.Contains("--auto-streaming", StringComparer.OrdinalIgnoreCase);

        Application.Run(new MainForm(background, applyStreaming, autoStreaming));
    }
}