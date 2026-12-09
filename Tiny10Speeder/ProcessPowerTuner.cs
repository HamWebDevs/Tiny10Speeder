using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Tiny10Speeder;

internal static class ProcessPowerTuner
{
    private const uint ProcessSetInformation = 0x0200;
    private const int ProcessPowerThrottling = 4;
    private const uint PowerThrottlingExecutionSpeed = 0x1;
    private const uint CurrentVersion = 1;

    private static readonly HashSet<string> ProtectedProcesses = new(StringComparer.OrdinalIgnoreCase)
    {
        "System", "Registry", "smss", "csrss", "wininit", "services",
        "lsass", "winlogon", "svchost", "dwm"
    };

    public static string SetEfficiencyMode(int processId, bool enabled)
    {
        try
        {
            using Process process = Process.GetProcessById(processId);
            if (processId <= 4 || ProtectedProcesses.Contains(process.ProcessName))
                return $"Refused to change protected Windows process: {process.ProcessName}.";

            if (process.SessionId != Process.GetCurrentProcess().SessionId)
                return "Only processes in the current interactive session can be changed.";

            IntPtr handle = OpenProcess(ProcessSetInformation, false, processId);
            if (handle == IntPtr.Zero)
                return $"Windows denied access to {process.ProcessName}. Try closing elevated apps or running Tiny10Speeder as administrator.";

            try
            {
                var state = new PowerThrottlingState
                {
                    Version = CurrentVersion,
                    ControlMask = PowerThrottlingExecutionSpeed,
                    StateMask = enabled ? PowerThrottlingExecutionSpeed : 0
                };

                bool success = SetProcessInformation(handle, ProcessPowerThrottling,
                    ref state, (uint)Marshal.SizeOf<PowerThrottlingState>());

                if (!success)
                {
                    int error = Marshal.GetLastWin32Error();
                    return $"Windows could not change power mode for {process.ProcessName} (error {error}). The process or OS may not support this feature.";
                }

                return enabled
                    ? $"Windows power throttling enabled for {process.ProcessName}. Background CPU work may use less power, but can run more slowly."
                    : $"Windows power throttling returned to the process default for {process.ProcessName}.";
            }
            finally
            {
                CloseHandle(handle);
            }
        }
        catch (ArgumentException)
        {
            return "That process has already closed.";
        }
        catch (Exception ex)
        {
            return $"Could not change process power mode: {ex.Message}";
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PowerThrottlingState
    {
        public uint Version;
        public uint ControlMask;
        public uint StateMask;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr OpenProcess(uint desiredAccess, [MarshalAs(UnmanagedType.Bool)] bool inheritHandle, int processId);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetProcessInformation(
        IntPtr process,
        int processInformationClass,
        ref PowerThrottlingState processInformation,
        uint processInformationSize);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(IntPtr handle);
}
