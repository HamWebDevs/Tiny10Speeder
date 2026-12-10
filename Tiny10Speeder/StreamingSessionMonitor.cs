using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Tiny10Speeder;

// Event-driven foreground detection. No timer, polling loop or process enumeration.
internal sealed class StreamingSessionMonitor : IDisposable
{
    private const uint EventSystemForeground = 0x0003;
    private const uint WineventOutOfContext = 0x0000;

    private readonly Action<bool> onSessionChanged;
    private readonly WinEventDelegate callback;
    private IntPtr hook;
    private bool inStreamingSession;
    private bool disposed;

    private static readonly HashSet<string> StreamingProcesses = new(StringComparer.OrdinalIgnoreCase)
    {
        "opera",
        "geforcenow",
        "geforcenowcontainer",
        "nvidiageforcenow",
        "nvidia geforce now"
    };

    public StreamingSessionMonitor(Action<bool> onSessionChanged)
    {
        this.onSessionChanged = onSessionChanged;
        callback = OnForegroundChanged;
    }

    public void Start()
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        if (hook != IntPtr.Zero) return;

        hook = SetWinEventHook(EventSystemForeground, EventSystemForeground, IntPtr.Zero,
            callback, 0, 0, WineventOutOfContext);

        if (hook == IntPtr.Zero)
            throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error(),
                "Windows could not register the foreground-window event hook.");

        IntPtr foreground = GetForegroundWindow();
        if (foreground != IntPtr.Zero)
            OnForegroundChanged(hook, EventSystemForeground, foreground, 0, 0, 0, 0);
    }

    public void Stop()
    {
        if (hook != IntPtr.Zero)
        {
            UnhookWinEvent(hook);
            hook = IntPtr.Zero;
        }

        if (inStreamingSession)
        {
            inStreamingSession = false;
            onSessionChanged(false);
        }
    }

    private void OnForegroundChanged(IntPtr winEventHook, uint eventType, IntPtr hwnd,
        int idObject, int idChild, uint eventThread, uint eventTime)
    {
        bool streaming = IsStreamingWindow(hwnd);
        if (streaming == inStreamingSession) return;

        inStreamingSession = streaming;
        try { onSessionChanged(streaming); }
        catch { /* Never allow a callback exception to escape into the Win32 event dispatcher. */ }
    }

    private static bool IsStreamingWindow(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero) return false;
        GetWindowThreadProcessId(hwnd, out uint processId);
        if (processId == 0) return false;

        try
        {
            using Process process = Process.GetProcessById((int)processId);
            return StreamingProcesses.Contains(process.ProcessName);
        }
        catch
        {
            return false;
        }
    }

    public void Dispose()
    {
        if (disposed) return;
        Stop();
        disposed = true;
        GC.KeepAlive(callback);
    }

    private delegate void WinEventDelegate(IntPtr hWinEventHook, uint eventType, IntPtr hwnd,
        int idObject, int idChild, uint dwEventThread, uint dwmsEventTime);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWinEventHook(uint eventMin, uint eventMax, IntPtr hmodWinEventProc,
        WinEventDelegate lpfnWinEventProc, uint idProcess, uint idThread, uint dwFlags);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWinEvent(IntPtr hWinEventHook);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
}
