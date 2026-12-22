using AsyncKeyedLock;
using BenchmarkDotNet.Attributes;
using DeterministicGuids;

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
        (200, 100),
        (200, 10_000),
        (10_000, 100),
        (100_000, 1)
    };

    [Params(0, 1, 5)] public int GuidReversals { get; set; }

    private AsyncNonKeyedLocker _locker = null!;

    private void Operation()
    {
        for (int i = 0; i < GuidReversals; i++)
        {
            var guid = DeterministicGuid.Create(DeterministicGuid.Namespaces.Events, i.ToString());
            var reversed = new string(guid.ToString().Reverse().ToArray());
            GC.KeepAlive(reversed);
        }
    }

    private Task RunTests<TReleaser>(Func<ValueTask<TReleaser>> acquire)
        where TReleaser : IDisposable
    {
        var (operationsPerWorker, contention) = Setting;
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var workers = new Task[contention];
        for (int i = 0; i < workers.Length; i++)
        {
            workers[i] = RunWorker();
        }

        // Hold the first lock until every worker has attempted to acquire it.
        start.SetResult();
        return Task.WhenAll(workers);

        async Task RunWorker()
        {
            for (int i = 0; i < operationsPerWorker; i++)
            {
                using var releaser = await acquire().ConfigureAwait(false);
                if (i == 0)
                {
                    await start.Task.ConfigureAwait(false);
                }
                Operation();
            }
        }
    }

    [GlobalSetup(Target = nameof(AsyncNonKeyedLock))]
    public void SetupAsyncNonKeyedLock() => _locker = new();

    [GlobalCleanup(Target = nameof(AsyncNonKeyedLock))]
    public void CleanupAsyncNonKeyedLock() => _locker.Dispose();

    [Benchmark(Description = "AsyncNonKeyedLocker")]
    public Task AsyncNonKeyedLock() => RunTests(() => _locker.LockAsync());
}
