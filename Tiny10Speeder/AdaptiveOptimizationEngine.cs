namespace Tiny10Speeder;

internal sealed class AdaptiveOptimizationEngine
{
    private static readonly TimeSpan MinimumProfileHold = TimeSpan.FromMinutes(5);
    private DateTime lastChange = DateTime.MinValue;
    private string? lastProfile;
    private string? lastPowerState;

    public string EvaluateAndApply(SystemOptimizer optimizer)
    {
        HardwareSnapshot hardware = HardwareSnapshot.Capture();
        MemorySnapshot memory = MemorySnapshot.Capture();
        string powerState = hardware.OnBattery ? "Battery" : "AC";

        // Battery transitions are acted on immediately. Other profile changes require
        // a sustained five-minute hold to avoid oscillation from brief workload spikes.
        string desired = hardware.OnBattery ? "Efficiency" : hardware.RecommendedProfile;
        bool memoryConstrained = memory.Pressure is "High" or "Critical";
        if (memoryConstrained && desired == "Responsiveness")
            desired = "Balanced";
        bool powerChanged = lastPowerState is not null && lastPowerState != powerState;
        bool profileChanged = lastProfile != desired;
        bool holdElapsed = DateTime.UtcNow - lastChange >= MinimumProfileHold;

        lastPowerState = powerState;
        if (!profileChanged)
            return $"Adaptive governor: {lastProfile} remains active. {memory.Summary}. {memory.Recommendation}";

        if (lastProfile is not null && !powerChanged && !holdElapsed)
            return $"Adaptive governor holding {lastProfile} to prevent profile oscillation. {memory.Summary}";

        string memoryNote = memoryConstrained
            ? "Memory pressure is elevated, so aggressive responsiveness tuning is held back; no processes are killed and no caches are flushed."
            : "Memory headroom is adequate for the selected processor policy.";

        string result = desired switch
        {
            "Efficiency" => optimizer.ApplyCpuProfile(true),
            "Responsiveness" => optimizer.ApplyResponsiveCpuProfile(),
            _ => optimizer.ApplyCpuProfile(false)
        };

        lastProfile = desired;
        lastChange = DateTime.UtcNow;
        return $"Adaptive governor selected {desired}. {hardware.Summary}. {memory.Summary}. {memoryNote} {memory.Recommendation} {result}";
    }

    public void Reset()
    {
        lastProfile = null;
        lastPowerState = null;
        lastChange = DateTime.MinValue;
    }
}
