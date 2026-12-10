using System.Diagnostics;
using System.Text.Json;

namespace Tiny10Speeder;

internal sealed class ServiceStartupAdvisor
{
    public string GetSummary()
    {
        const string script = "Get-CimInstance Win32_Service | Select-Object Name,DisplayName,StartMode,State,StartName,PathName | ConvertTo-Json -Compress";
        var start = new ProcessStartInfo
        {
            FileName = Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe"),
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        start.ArgumentList.Add("-NoProfile");
        start.ArgumentList.Add("-NonInteractive");
        start.ArgumentList.Add("-Command");
        start.ArgumentList.Add(script);

        using Process process = Process.Start(start)
            ?? throw new InvalidOperationException("Could not start Windows PowerShell.");
        Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
        Task<string> errorTask = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(20000))
        {
            process.Kill(true);
            throw new TimeoutException("Windows service inventory timed out.");
        }
        process.WaitForExit();
        string output = outputTask.GetAwaiter().GetResult();
        string error = errorTask.GetAwaiter().GetResult();
        if (process.ExitCode != 0)
            throw new InvalidOperationException(string.IsNullOrWhiteSpace(error) ? "Service inventory failed." : error);
        if (string.IsNullOrWhiteSpace(output) || output.Trim() == "null")
            throw new InvalidOperationException("Windows returned no service inventory.");

        using JsonDocument doc = JsonDocument.Parse(output);
        IEnumerable<JsonElement> services = doc.RootElement.ValueKind == JsonValueKind.Array
            ? doc.RootElement.EnumerateArray().ToArray()
            : new[] { doc.RootElement };

        var automatic = services.Where(s => Read(s, "StartMode") == "Auto").ToArray();
        var running = automatic.Count(s => Read(s, "State") == "Running");
        var thirdParty = automatic.Count(s =>
        {
            string path = Read(s, "PathName") ?? "";
            return !path.Contains("\\Windows\\", StringComparison.OrdinalIgnoreCase) &&
                   !path.Contains("\\Microsoft\\", StringComparison.OrdinalIgnoreCase);
        });

        string examples = string.Join(", ", automatic
            .Where(s => !string.IsNullOrWhiteSpace(Read(s, "DisplayName")))
            .Select(s => Read(s, "DisplayName")!)
            .Take(12));

        return $"Service inventory (read-only): {automatic.Length} automatic-start services, {running} currently running, {thirdParty} paths not obviously under Windows/Microsoft folders. Examples: {examples}. This is not a disable list: services may have dependencies, triggers or hardware roles. Review individual vendors before changing anything.";
    }

    private static string? Read(JsonElement item, string property) =>
        item.TryGetProperty(property, out JsonElement value) && value.ValueKind != JsonValueKind.Null
            ? value.ToString()
            : null;
}
