using AsyncKeyedLock;
using BenchmarkDotNet.Attributes;
using DeterministicGuids;
using Proto.Utilities.Benchmark;
using System.Runtime.CompilerServices;

namespace AsyncNonKeyedLockBenchmarks;

[Config(typeof(ComparisonConfig))]
[MemoryDiagnoser]
[JsonExporterAttribute.Full]
[JsonExporterAttribute.FullCompressed]
public class Benchmarks
{
    [ParamsSource(nameof(Configurations))]
    public (int OperationsPerWorker, int Contention) Setting { get; set; }
    public (int OperationsPerWorker, int Contention)[] Configurations { get; } =
    {
        (10_000, 1),
        (1_000, 10),
        (100, 100),
        (10, 1_000)
    };

    [Params(0, 1, 5)] public int GuidReversals { get; set; }

    private AsyncNonKeyedLocker _locker = null!;
    private AsyncBenchmarkThreadHelper _threadHelper = null!;

    private void Operation()
    {
        for (int i = 0; i < GuidReversals; i++)
        {
            var guid = DeterministicGuid.Create(DeterministicGuid.Namespaces.Events, i.ToString());
            var reversed = new string(guid.ToString().Reverse().ToArray());
            GC.KeepAlive(reversed);
        }
    }

    private void SetupWorkers(Func<ValueTask> worker, int contention)
    {
        _threadHelper = new(contention);
        for (int i = 0; i < contention; i++)
        {
            _threadHelper.Add(worker);
        }
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _threadHelper.Dispose();
        _locker?.Dispose();
    }

    [GlobalSetup(Target = nameof(AsyncNonKeyedLock))]
    public void SetupAsyncNonKeyedLock()
    {
        _locker = new();
        var (operationsPerWorker, contention) = Setting;
        SetupWorkers(Worker, contention);

        // Pool the worker state machine to reduce allocations from the benchmark itself.
        [AsyncMethodBuilder(typeof(PoolingAsyncValueTaskMethodBuilder))]
        async ValueTask Worker()
        {
            for (int i = 0; i < operationsPerWorker; i++)
            {
                using (await _locker.LockAsync().ConfigureAwait(false))
                {
                    Operation();
                }
            }
        }
    }

    [Benchmark(Description = "AsyncNonKeyedLocker")]
    public ValueTask AsyncNonKeyedLock() => _threadHelper.ExecuteAndWaitAsync();
}
