using System.Diagnostics;

namespace Tiny10Speeder;

internal sealed class WindowsInternalsMonitor : IDisposable
{
    private readonly PerformanceCounter? dpcTime;
    private readonly PerformanceCounter? interruptTime;
    private readonly PerformanceCounter? processorQueue;
    private readonly PerformanceCounter? contextSwitches;
    private readonly PerformanceCounter? processorPerformance;
    private readonly PerformanceCounter? processorUtility;
    private readonly PerformanceCounter? diskLatency;
    private readonly PerformanceCounter? diskQueue;

    public WindowsInternalsMonitor()
    {
        dpcTime = CreateCounter("Processor", "% DPC Time", "_Total");
        interruptTime = CreateCounter("Processor", "% Interrupt Time", "_Total");
        processorQueue = CreateCounter("System", "Processor Queue Length");
        contextSwitches = CreateCounter("System", "Context Switches/sec");

        // These counters are not exposed by every Windows image or performance-counter
        // configuration. Missing counters remain n/a rather than being treated as zero.
        processorPerformance = CreateCounter("Processor Information", "% Processor Performance", "_Total");
        processorUtility = CreateCounter("Processor Information", "% Processor Utility", "_Total");
        diskLatency = CreateCounter("PhysicalDisk", "Avg. Disk sec/Transfer", "_Total");
        diskQueue = CreateCounter("PhysicalDisk", "Current Disk Queue Length", "_Total");

        Prime(dpcTime);
        Prime(interruptTime);
        Prime(processorQueue);
        Prime(contextSwitches);
        Prime(processorPerformance);
        Prime(processorUtility);
        Prime(diskLatency);
        Prime(diskQueue);
    }

    public string CaptureSummary()
    {
        string dpc = Format(Read(dpcTime), "0.0") + "%";
        string interrupts = Format(Read(interruptTime), "0.0") + "%";
        string queue = Format(Read(processorQueue), "0.0");
        string switches = Format(Read(contextSwitches), "0") + "/s";
        string performance = Format(Read(processorPerformance), "0") + "%";
        string utility = Format(Read(processorUtility), "0") + "%";

        float? latencySeconds = Read(diskLatency);
        string latency = latencySeconds.HasValue && latencySeconds.Value >= 0
            ? (latencySeconds.Value * 1000).ToString("0.0") + " ms"
            : "n/a";
        string diskQueueValue = Format(Read(diskQueue), "0.0");

        return $"Kernel: DPC {dpc} | IRQ {interrupts} | queue {queue} | switches {switches}\r\n" +
               $"CPU perf {performance} | utility {utility} | disk latency {latency} | disk queue {diskQueueValue}";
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
        processorPerformance?.Dispose();
        processorUtility?.Dispose();
        diskLatency?.Dispose();
        diskQueue?.Dispose();
    }
}
