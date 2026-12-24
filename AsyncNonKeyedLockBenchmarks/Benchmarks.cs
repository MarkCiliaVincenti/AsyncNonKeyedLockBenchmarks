using AsyncKeyedLock;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Engines;

namespace AsyncNonKeyedLockBenchmarks;

[MemoryDiagnoser]
[JsonExporterAttribute.Full]
[JsonExporterAttribute.FullCompressed]
public class Benchmarks
{
    [ParamsSource(nameof(Configurations))]
    public (int OperationsPerWorker, int Threads) Setting { get; set; }
    public (int OperationsPerWorker, int Threads)[] Configurations { get; } =
    [
        // Max 4 threads to avoid gross oversubscription on GitHub 4-vCPU runners.
        // 16 acquisitions on every benchmark.
        // One worker per thread.
        (16, 1),
        (8, 2),
        (4, 4),
    ];

    [ParamsAllValues]
    public bool DoAsyncWork { get; set; }

    private AsyncNonKeyedLocker _locker = null!;
    private Nito.AsyncEx.AsyncLock _asyncEx = null!;
    private AsyncUtilities.AsyncLock _asyncUtilities = null!;
    private NeoSmart.AsyncLock.AsyncLock _neoSmart = null!;
    private Proto.Promises.Threading.AsyncLock _protoPromise = null!;

    private readonly SimulatedSingleConsumerAsyncWorker _simulatedAsyncWorker = new();
    private WorkerLoops _workers = null!;

    private void GlobalSetup(Func<WorkloadValueTaskSource, ValueTask> startWorkerLoop)
    {
        var (operationsPerWorker, threads) = Setting;
        // One worker per thread.
        _workers = new(threads);
        for (int i = 0; i < threads; i++)
        {
            _workers.AddLoop(startWorkerLoop);
        }
        if (DoAsyncWork)
        {
            // Every acquisition awaits the simulated async work once, and each await needs one completion.
            // This action is queued behind the workers, so it runs on whichever benchmark thread is free first,
            // rather than needing an extra thread, and not on the caller after ExecuteAndWaitAsync returns.
            int completions = operationsPerWorker * threads;
            _workers.AddAction(() =>
            {
                _simulatedAsyncWorker.NotifyCompletions(completions);
                return default;
            });
        }
    }

    private ValueTask Execute() => _workers.ExecuteAndWaitAsync();

    // A worker loop that failed exits, so it stops consuming the simulated async work.
    // Fault the simulated work too, so its producer fails the execution instead of waiting forever.
    private void OnWorkerFault(WorkloadValueTaskSource source, Exception e)
    {
        _simulatedAsyncWorker.Fault();
        source.SetException(e);
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _workers.Dispose();
        _locker?.Dispose();
    }

    [GlobalSetup(Target = nameof(AsyncNonKeyedLock))]
    public void SetupAsyncNonKeyedLock()
    {
        _locker = new();
        var (operationsPerWorker, _) = Setting;
        GlobalSetup(WorkerLoop);

        // A long-lived loop that runs one worker's acquisitions on each execution (see WorkerLoops).
        // Each lock has its own copy of this loop on purpose. The lock must be awaited directly in the long-lived async method,
        // so each library's own awaiter is used and the state machine is allocated once and reused for every acquisition.
        // Sharing the loop would put a delegate call and an extra async method or await around every acquisition,
        // which would change what is measured.
        async ValueTask WorkerLoop(WorkloadValueTaskSource source)
        {
            try
            {
                for (var isComplete = source.GetIsComplete(); !await isComplete; isComplete = source.SetResultAndGetIsComplete(default))
                {
                    for (int i = 0; i < operationsPerWorker; i++)
                    {
                        using (await _locker.LockAsync().ConfigureAwait(false))
                        {
                            if (DoAsyncWork) await _simulatedAsyncWorker;
                        }
                    }
                }
            }
            catch (Exception e)
            {
                OnWorkerFault(source, e);
            }
        }
    }

    [Benchmark(Baseline = true, Description = "AsyncNonKeyedLocker")]
    public ValueTask AsyncNonKeyedLock() => Execute();

    [GlobalSetup(Target = nameof(AsyncUtilities))]
    public void SetupAsyncUtilities()
    {
        _asyncUtilities = new();
        var (operationsPerWorker, _) = Setting;
        GlobalSetup(WorkerLoop);

        async ValueTask WorkerLoop(WorkloadValueTaskSource source)
        {
            try
            {
                for (var isComplete = source.GetIsComplete(); !await isComplete; isComplete = source.SetResultAndGetIsComplete(default))
                {
                    for (int i = 0; i < operationsPerWorker; i++)
                    {
                        using (await _asyncUtilities.LockAsync().ConfigureAwait(false))
                        {
                            if (DoAsyncWork) await _simulatedAsyncWorker;
                        }
                    }
                }
            }
            catch (Exception e)
            {
                OnWorkerFault(source, e);
            }
        }
    }

    [Benchmark(Description = "AsyncUtilities")]
    public ValueTask AsyncUtilities() => Execute();

    [GlobalSetup(Target = nameof(NeoSmart))]
    public void SetupNeoSmart()
    {
        _neoSmart = new();
        var (operationsPerWorker, _) = Setting;
        GlobalSetup(WorkerLoop);

        async ValueTask WorkerLoop(WorkloadValueTaskSource source)
        {
            try
            {
                for (var isComplete = source.GetIsComplete(); !await isComplete; isComplete = source.SetResultAndGetIsComplete(default))
                {
                    for (int i = 0; i < operationsPerWorker; i++)
                    {
                        using (await _neoSmart.LockAsync().ConfigureAwait(false))
                        {
                            if (DoAsyncWork) await _simulatedAsyncWorker;
                        }
                    }
                }
            }
            catch (Exception e)
            {
                OnWorkerFault(source, e);
            }
        }
    }

    [Benchmark(Description = "NeoSmart.AsyncLock")]
    public ValueTask NeoSmart() => Execute();

    [GlobalSetup(Target = nameof(AsyncEx))]
    public void SetupAsyncEx()
    {
        _asyncEx = new();
        var (operationsPerWorker, _) = Setting;
        GlobalSetup(WorkerLoop);

        async ValueTask WorkerLoop(WorkloadValueTaskSource source)
        {
            try
            {
                for (var isComplete = source.GetIsComplete(); !await isComplete; isComplete = source.SetResultAndGetIsComplete(default))
                {
                    for (int i = 0; i < operationsPerWorker; i++)
                    {
                        using (await _asyncEx.LockAsync().ConfigureAwait(false))
                        {
                            if (DoAsyncWork) await _simulatedAsyncWorker;
                        }
                    }
                }
            }
            catch (Exception e)
            {
                OnWorkerFault(source, e);
            }
        }
    }

    [Benchmark(Description = "Nito.AsyncEx.Coordination")]
    public ValueTask AsyncEx() => Execute();

    [GlobalSetup(Target = nameof(ProtoPromise))]
    public void SetupProtoPromise()
    {
        // ProtoPromise skips capturing the ExecutionContext by default for performance,
        // enable it to be more fair to the other types that use `async ValueTask` that captures it by default.
        Proto.Promises.Promise.Config.AsyncFlowExecutionContextEnabled = true;

        _protoPromise = new();
        var (operationsPerWorker, _) = Setting;
        GlobalSetup(source => WorkerLoop(source).AsValueTask());

        // ProtoPromise AsyncLock returns Promise, so we await it in an `async Promise`.
        // Other types return Task or ValueTask, so we await them in `async ValueTask`.
        // Each async method builder optimizes awaits of its own task type and falls back to the general awaiter
        // mechanism for other types, so awaiting each lock in its own library's async method is the like-for-like
        // comparison. BenchmarkDotNet 0.16 does the same for benchmarks that return a custom task-like type.
        async Proto.Promises.Promise WorkerLoop(WorkloadValueTaskSource source)
        {
            try
            {
                for (var isComplete = source.GetIsComplete(); !await isComplete; isComplete = source.SetResultAndGetIsComplete(default))
                {
                    for (int i = 0; i < operationsPerWorker; i++)
                    {
                        // Default continueOnCapturedContext (true), which is not the same as ConfigureAwait on the other locks.
                        // The other locks always resume their waiters asynchronously. With no SynchronizationContext here,
                        // `true` resumes the next waiter on the thread pool too, so it's the only comparable option.
                        // `false` lets ProtoPromise resume waiters inline on the releasing thread, which the other locks don't support.
                        using (await _protoPromise.LockAsync())
                        {
                            if (DoAsyncWork) await _simulatedAsyncWorker;
                        }
                    }
                }
            }
            catch (Exception e)
            {
                OnWorkerFault(source, e);
            }
        }
    }

    [Benchmark(Description = "ProtoPromise.AsyncLock")]
    public ValueTask ProtoPromise() => Execute();
}
