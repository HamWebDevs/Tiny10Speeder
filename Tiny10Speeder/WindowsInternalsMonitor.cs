using System.Diagnostics;

namespace Tiny10Speeder;

internal sealed class WindowsInternalsMonitor : IDisposable
{
    private readonly PerformanceCounter? dpcTime;
    private readonly PerformanceCounter? interruptTime;
    private readonly PerformanceCounter? processorQueue;
    private readonly PerformanceCounter? contextSwitches;

    public WindowsInternalsMonitor()
    {
        dpcTime = CreateCounter("Processor", "% DPC Time", "_Total");
        interruptTime = CreateCounter("Processor", "% Interrupt Time", "_Total");
        processorQueue = CreateCounter("System", "Processor Queue Length");
        contextSwitches = CreateCounter("System", "Context Switches/sec");

        Prime(dpcTime);
        Prime(interruptTime);
        Prime(processorQueue);
        Prime(contextSwitches);
    }

    public string CaptureSummary()
    {
        string dpc = Format(Read(dpcTime), "0.0") + "%";
        string interrupts = Format(Read(interruptTime), "0.0") + "%";
        string queue = Format(Read(processorQueue), "0.0");
        string switches = Format(Read(contextSwitches), "0") + "/s";
        return $"Kernel: DPC {dpc} | IRQ {interrupts} | queue {queue} | context switches {switches}";
    }

    private static PerformanceCounter? CreateCounter(string category, string counter, string? instance = null)
    {
        try
        {
            return instance is null
                ? new PerformanceCounter(category, counter)
                : new PerformanceCounter(category, counter, instance);
        }
        catch { return null; }
    }

    private static void Prime(PerformanceCounter? counter)
    {
        try { _ = counter?.NextValue(); } catch { }
    }

    private static float? Read(PerformanceCounter? counter)
    {
        try { return counter?.NextValue(); } catch { return null; }
    }

    private static string Format(float? value, string format) =>
        value.HasValue ? value.Value.ToString(format) : "n/a";

    public void Dispose()
    {
        dpcTime?.Dispose();
        interruptTime?.Dispose();
        processorQueue?.Dispose();
        contextSwitches?.Dispose();
    }
}
