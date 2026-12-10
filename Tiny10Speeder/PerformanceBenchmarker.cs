using System.Diagnostics;
using System.Text.Json;

namespace Tiny10Speeder;

internal sealed class PerformanceBenchmarker
{
    private readonly string baselinePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Tiny10Speeder", "benchmark-baseline.json");

    public string Run()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(baselinePath)!);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        long primes = CountPrimes(TimeSpan.FromSeconds(3));
        double memoryGbPerSecond = MeasureMemoryCopy(TimeSpan.FromSeconds(2));

        var current = new BenchmarkResult
        {
            TimestampUtc = DateTime.UtcNow,
            PrimeOperations = primes,
            MemoryCopyGbPerSecond = memoryGbPerSecond
        };

        if (!File.Exists(baselinePath))
        {
            Save(current);
            return $"Baseline saved. CPU prime throughput: {primes:N0} primes / 3 sec. Memory copy: {memoryGbPerSecond:0.00} GB/s. Run again after a change to compare.";
        }

        BenchmarkResult? baseline = null;
        try { baseline = JsonSerializer.Deserialize<BenchmarkResult>(File.ReadAllText(baselinePath)); }
        catch { }

        if (baseline is null || baseline.PrimeOperations <= 0 || baseline.MemoryCopyGbPerSecond <= 0)
        {
            Save(current);
            return $"Previous baseline was unreadable and has been replaced. CPU: {primes:N0}; memory: {memoryGbPerSecond:0.00} GB/s.";
        }

        double cpuChange = (primes - baseline.PrimeOperations) * 100d / baseline.PrimeOperations;
        double memoryChange = (memoryGbPerSecond - baseline.MemoryCopyGbPerSecond) * 100d / baseline.MemoryCopyGbPerSecond;
        Save(current);

        return $"Compared with previous run: CPU throughput {cpuChange:+0.0;-0.0;0.0}% ({primes:N0} vs {baseline.PrimeOperations:N0}); memory copy {memoryChange:+0.0;-0.0;0.0}% ({memoryGbPerSecond:0.00} vs {baseline.MemoryCopyGbPerSecond:0.00} GB/s). Synthetic results vary with background load, heat and power state.";
    }

    private static long CountPrimes(TimeSpan duration)
    {
        var timer = Stopwatch.StartNew();
        long count = 0;
        int candidate = 2;
        while (timer.Elapsed < duration)
        {
            if (IsPrime(candidate)) count++;
            candidate++;
        }
        return count;
    }

    private static bool IsPrime(int value)
    {
        if (value < 2) return false;
        if (value == 2) return true;
        if ((value & 1) == 0) return false;
        for (int divisor = 3; (long)divisor * divisor <= value; divisor += 2)
            if (value % divisor == 0) return false;
        return true;
    }

    private static double MeasureMemoryCopy(TimeSpan duration)
    {
        const int bytes = 32 * 1024 * 1024;
        byte[] source = new byte[bytes];
        byte[] destination = new byte[bytes];
        var random = new Random(12345);
        random.NextBytes(source);
        long copied = 0;
        var timer = Stopwatch.StartNew();
        while (timer.Elapsed < duration)
        {
            Buffer.BlockCopy(source, 0, destination, 0, bytes);
            copied += bytes;
        }
        GC.KeepAlive(destination);
        return copied / timer.Elapsed.TotalSeconds / 1_000_000_000d;
    }

    private void Save(BenchmarkResult result)
    {
        string temp = baselinePath + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(temp, baselinePath, true);
    }

    private sealed class BenchmarkResult
    {
        public DateTime TimestampUtc { get; set; }
        public long PrimeOperations { get; set; }
        public double MemoryCopyGbPerSecond { get; set; }
    }
}
