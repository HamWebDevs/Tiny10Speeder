using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Tiny10Speeder;

// Waits on Windows Memory Manager notifications. No timer and no periodic memory polling.
internal sealed class MemoryPressureMonitor : IDisposable
{
    private const uint WaitObject0 = 0;
    private const uint WaitFailed = 0xFFFFFFFF;
    private const int LowMemoryResourceNotification = 0;
    private const int HighMemoryResourceNotification = 1;

    private readonly IntPtr lowMemoryHandle;
    private readonly IntPtr highMemoryHandle;
    private readonly EventWaitHandle stopEvent = new(false, EventResetMode.ManualReset);
    private readonly Action<bool, MemoryPressureSnapshot> onPressureChanged;
    private readonly Action<string> onError;
    private Thread? worker;
    private volatile bool disposed;

    public MemoryPressureMonitor(Action<bool, MemoryPressureSnapshot> onPressureChanged, Action<string> onError)
    {
        this.onPressureChanged = onPressureChanged;
        this.onError = onError;
        lowMemoryHandle = CreateMemoryResourceNotification(LowMemoryResourceNotification);
        if (lowMemoryHandle == IntPtr.Zero)
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Windows could not create a low-memory notification.");

        highMemoryHandle = CreateMemoryResourceNotification(HighMemoryResourceNotification);
        if (highMemoryHandle == IntPtr.Zero)
        {
            int error = Marshal.GetLastWin32Error();
            CloseHandle(lowMemoryHandle);
            throw new Win32Exception(error, "Windows could not create a memory-recovery notification.");
        }
    }

    public void Start()
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        if (worker is not null) return;
        worker = new Thread(WatchMemoryState) { IsBackground = true, Name = "Tiny10Speeder memory notifications" };
        worker.Start();
    }

    private void WatchMemoryState()
    {
        try
        {
            bool low = QueryMemoryState(lowMemoryHandle);
            if (low) Publish(true);

            while (!disposed)
            {
                // Wait for the opposite threshold. The neutral band is not polled.
                IntPtr nextCondition = low ? highMemoryHandle : lowMemoryHandle;
                IntPtr[] handles =
                {
                    stopEvent.SafeWaitHandle.DangerousGetHandle(),
                    nextCondition
                };
                uint result = WaitForMultipleObjects(2, handles, false, uint.MaxValue);
                if (result == WaitObject0) return;

                if (result == WaitObject0 + 1)
                {
                    bool conditionExists = QueryMemoryState(nextCondition);
                    bool nextLowState = !low;
                    if (conditionExists && nextLowState != low)
                    {
                        low = nextLowState;
                        Publish(low);
                    }
                    continue;
                }

                if (result == WaitFailed)
                    throw new Win32Exception(Marshal.GetLastWin32Error(), "Windows memory notification wait failed.");
                throw new InvalidOperationException("Windows returned an unexpected memory notification wait result.");
            }
        }
        catch (Exception ex)
        {
            if (!disposed)
            {
                try { onError(ex.Message); }
                catch { /* Observer errors must not escape the worker thread. */ }
            }
        }
    }

    private void Publish(bool low)
    {
        MemoryPressureSnapshot snapshot = ReadSnapshot();
        try { onPressureChanged(low, snapshot); }
        catch { /* Observer errors must not terminate the notification worker. */ }
    }

    private static bool QueryMemoryState(IntPtr handle)
    {
        if (!QueryMemoryResourceNotification(handle, out bool state))
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Windows could not query memory notification state.");
        return state;
    }

    private static MemoryPressureSnapshot ReadSnapshot()
    {
        var status = new MemoryStatusEx { Length = (uint)Marshal.SizeOf<MemoryStatusEx>() };
        if (!GlobalMemoryStatusEx(ref status))
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Windows could not read current memory status.");
        return new MemoryPressureSnapshot(status.MemoryLoad,
            status.AvailablePhysical / (1024UL * 1024UL),
            status.TotalPhysical / (1024UL * 1024UL));
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        stopEvent.Set();
        worker?.Join();
        stopEvent.Dispose();
        CloseHandle(lowMemoryHandle);
        CloseHandle(highMemoryHandle);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatusEx
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhysical;
        public ulong AvailablePhysical;
        public ulong TotalPageFile;
        public ulong AvailablePageFile;
        public ulong TotalVirtual;
        public ulong AvailableVirtual;
        public ulong AvailableExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr CreateMemoryResourceNotification(int notificationType);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool QueryMemoryResourceNotification(IntPtr resourceNotificationHandle,
        [MarshalAs(UnmanagedType.Bool)] out bool resourceState);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint WaitForMultipleObjects(uint count, IntPtr[] handles,
        [MarshalAs(UnmanagedType.Bool)] bool waitAll, uint milliseconds);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx buffer);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(IntPtr handle);
}

internal readonly record struct MemoryPressureSnapshot(
    uint MemoryLoadPercent,
    ulong AvailablePhysicalMb,
    ulong TotalPhysicalMb);
