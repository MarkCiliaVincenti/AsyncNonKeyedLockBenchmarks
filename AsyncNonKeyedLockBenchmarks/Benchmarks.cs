using AsyncKeyedLock;
using BenchmarkDotNet.Attributes;
using DeterministicGuids;
using Proto.Utilities.Benchmark;
using System.Runtime.CompilerServices;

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
        (10_000, 1),
        (1_000, 10),
        (100, 100),
        (10, 1_000)
    };

    [Params(0, 1, 5)] public int GuidReversals { get; set; }

    private AsyncNonKeyedLocker _locker = null!;
    private Nito.AsyncEx.AsyncLock _asyncEx = null!;
    private AsyncUtilities.AsyncLock _asyncUtilities = null!;
    private NeoSmart.AsyncLock.AsyncLock _neoSmart = null!;
    private Proto.Promises.Threading.AsyncLock _protoPromise = null!;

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
        _threadHelper = [with(contention)];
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

        // Pooling worker to avoid interfering with allocation results.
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

    [Benchmark(Baseline = true, Description = "AsyncNonKeyedLocker")]
    public ValueTask AsyncNonKeyedLock() => _threadHelper.ExecuteAndWaitAsync();

    [GlobalSetup(Target = nameof(AsyncUtilities))]
    public void SetupAsyncUtilities()
    {
        _asyncUtilities = new();
        var (operationsPerWorker, contention) = Setting;
        SetupWorkers(Worker, contention);

        // Pooling worker to avoid interfering with allocation results.
        [AsyncMethodBuilder(typeof(PoolingAsyncValueTaskMethodBuilder))]
        async ValueTask Worker()
        {
            for (int i = 0; i < operationsPerWorker; i++)
            {
                using (await _asyncUtilities.LockAsync().ConfigureAwait(false))
                {
                    Operation();
                }
            }
        }
    }

    [Benchmark(Description = "AsyncUtilities")]
    public ValueTask AsyncUtilities() => _threadHelper.ExecuteAndWaitAsync();

    [GlobalSetup(Target = nameof(NeoSmart))]
    public void SetupNeoSmart()
    {
        _neoSmart = new();
        var (operationsPerWorker, contention) = Setting;
        SetupWorkers(Worker, contention);

        // Pooling worker to avoid interfering with allocation results.
        [AsyncMethodBuilder(typeof(PoolingAsyncValueTaskMethodBuilder))]
        async ValueTask Worker()
        {
            for (int i = 0; i < operationsPerWorker; i++)
            {
                using (await _neoSmart.LockAsync().ConfigureAwait(false))
                {
                    Operation();
                }
            }
        }
    }

    [Benchmark(Description = "NeoSmart.AsyncLock")]
    public ValueTask NeoSmart() => _threadHelper.ExecuteAndWaitAsync();

    [GlobalSetup(Target = nameof(AsyncEx))]
    public void SetupAsyncEx()
    {
        _asyncEx = new();
        var (operationsPerWorker, contention) = Setting;
        SetupWorkers(Worker, contention);

        // Pooling worker to avoid interfering with allocation results.
        [AsyncMethodBuilder(typeof(PoolingAsyncValueTaskMethodBuilder))]
        async ValueTask Worker()
        {
            for (int i = 0; i < operationsPerWorker; i++)
            {
                using (await _asyncEx.LockAsync().ConfigureAwait(false))
                {
                    Operation();
                }
            }
        }
    }

    [Benchmark(Description = "Nito.AsyncEx.Coordination")]
    public ValueTask AsyncEx() => _threadHelper.ExecuteAndWaitAsync();

    [GlobalSetup(Target = nameof(ProtoPromise))]
    public void SetupProtoPromise()
    {
        _protoPromise = new();
        var (operationsPerWorker, contention) = Setting;
        SetupWorkers(Worker, contention);

        // ProtoPromise AsyncLock returns Promise, so we await it in an `async Promise` and wrap it in `async ValueTask` for the thread helper.
        // Other types return Task or ValueTask, so we await them in `async ValueTask` directly.
        [AsyncMethodBuilder(typeof(PoolingAsyncValueTaskMethodBuilder))]
        async ValueTask Worker() => await WorkerCore();

        async Proto.Promises.Promise WorkerCore()
        {
            for (int i = 0; i < operationsPerWorker; i++)
            {
                using (await _protoPromise.LockAsync())
                {
                    Operation();
                }
            }
        }
    }

    [Benchmark(Description = "ProtoPromise.AsyncLock")]
    public ValueTask ProtoPromise() => _threadHelper.ExecuteAndWaitAsync();
}
