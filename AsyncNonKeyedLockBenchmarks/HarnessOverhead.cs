using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Engines;

namespace AsyncNonKeyedLockBenchmarks;

// Measures the benchmark harness alone: the same threads, worker loops and loop as Benchmarks with DoAsyncWork false, but no lock.
// Compare its time with the lock benchmarks for the same setting to see how much of their time is harness overhead.
[MemoryDiagnoser]
public class HarnessOverhead
{
    [ParamsSource(nameof(Configurations))]
    public (int OperationsPerWorker, int Threads) Setting { get; set; }
    public IEnumerable<(int OperationsPerWorker, int Threads)> Configurations => new Benchmarks().Configurations;

    private WorkerLoops _workers = null!;

    [GlobalSetup]
    public void Setup()
    {
        var (operationsPerWorker, threads) = Setting;
        _workers = new(threads);
        // Same structure as Benchmarks: one worker per thread.
        for (int i = 0; i < threads; i++)
        {
            _workers.AddLoop(WorkerLoop);
        }

        // Same worker loop as the lock benchmarks, with an empty critical section and no lock.
        async ValueTask WorkerLoop(WorkloadValueTaskSource source)
        {
            try
            {
                for (var isComplete = source.GetIsComplete(); !await isComplete; isComplete = source.SetResultAndGetIsComplete(default))
                {
                    for (int i = 0; i < operationsPerWorker; i++)
                    {
                    }
                }
            }
            catch (Exception e)
            {
                source.SetException(e);
            }
        }
    }

    [GlobalCleanup]
    public void Cleanup() => _workers.Dispose();

    [Benchmark(Description = "No lock")]
    public ValueTask NoLock() => _workers.ExecuteAndWaitAsync();
}
