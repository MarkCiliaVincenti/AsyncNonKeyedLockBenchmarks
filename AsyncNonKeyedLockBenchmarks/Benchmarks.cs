using AsyncKeyedLock;
using BenchmarkDotNet.Attributes;
using DeterministicGuids;

namespace AsyncNonKeyedLockBenchmarks;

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
        (10_000, 100)
    };

    [Params(0, 1, 5)] public int GuidReversals { get; set; }

    private AsyncNonKeyedLocker _locker = null!;
    private Nito.AsyncEx.AsyncLock _asyncEx = null!;
    private AsyncUtilities.AsyncLock _asyncUtilities = null!;
    private NeoSmart.AsyncLock.AsyncLock _neoSmart = null!;
    private Proto.Promises.Threading.AsyncLock _protoPromise = null!;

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

    [Benchmark(Baseline = true, Description = "AsyncNonKeyedLocker")]
    public Task AsyncNonKeyedLock() => RunTests(() => _locker.LockAsync());

    [GlobalSetup(Target = nameof(AsyncEx))]
    public void SetupAsyncEx() => _asyncEx = new();

    [Benchmark(Description = "Nito.AsyncEx.Coordination")]
    public Task AsyncEx() => RunTests(() => new ValueTask<IDisposable>(_asyncEx.LockAsync().AsTask()));

    [GlobalSetup(Target = nameof(AsyncUtilities))]
    public void SetupAsyncUtilities() => _asyncUtilities = new();

    [Benchmark(Description = "AsyncUtilities")]
    public Task AsyncUtilities() => RunTests(() => _asyncUtilities.LockAsync());

    [GlobalSetup(Target = nameof(NeoSmart))]
    public void SetupNeoSmart() => _neoSmart = new();

    [Benchmark(Description = "NeoSmart.AsyncLock")]
    public Task NeoSmart() => RunTests(() => new ValueTask<IDisposable>(_neoSmart.LockAsync()));

    [GlobalSetup(Target = nameof(ProtoPromise))]
    public void SetupProtoPromise() => _protoPromise = new();

    [Benchmark(Description = "ProtoPromise.AsyncLock")]
    public Task ProtoPromise() => RunTests(() => _protoPromise.LockAsync().AsValueTask());
}
