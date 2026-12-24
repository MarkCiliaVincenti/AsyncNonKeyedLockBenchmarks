using System.Runtime.CompilerServices;

namespace AsyncNonKeyedLockBenchmarks;

// Simulates async work that only supports a single consumer at a time, so the caller must synchronize access to it.
internal sealed class SimulatedSingleConsumerAsyncWorker
{
    private readonly object _lock = new();
    private Action? _continuation;
    private bool _faulted;

    // Called by a worker that failed, so it won't consume its remaining completions.
    // The producer then throws instead of waiting forever for a consumer that will never come.
    public void Fault()
    {
        lock (_lock)
        {
            _faulted = true;
            Monitor.PulseAll(_lock);
        }
    }

    // Called from one of the benchmark threads, once its own worker has yielded, to continue all async workers.
    public void NotifyCompletions(int count)
    {
        for (; count > 0; count--)
        {
            Notify();
        }
    }

    private void Notify()
    {
        // Check outside the lock if a consumer is already hooked up, retrying with a spin-wait.
        var spinner = new SpinWait();
        do
        {
            if (Volatile.Read(ref _continuation) is { } c)
            {
                _continuation = null;
                c.Invoke();
                return;
            }

            spinner.SpinOnce(sleep1Threshold: -1);
        }
        while (!spinner.NextSpinWillYield);

        Action continuation;
        lock (_lock)
        {
            while (true)
            {
                if (_continuation is { } c)
                {
                    // Exit the lock before invoking the continuation.
                    continuation = c;
                    goto Notify;
                }
                if (_faulted)
                {
                    throw new InvalidOperationException("A worker failed, so it won't consume the remaining completions.");
                }
                // Wait for the next consumer.
                Monitor.Wait(_lock);
            }
        }
    Notify:
        _continuation = null;
        continuation.Invoke();
    }

    private void AddWaiter(Action continuation)
    {
        lock (_lock)
        {
            if (_continuation is not null)
            {
                throw new InvalidOperationException("SimulatedSingleConsumerAsyncWorker only supports a single consumer at a time.");
            }
            _continuation = continuation;
            // Notify the producer that a consumer is waiting.
            Monitor.Pulse(_lock);
        }
    }

    public Awaiter GetAwaiter() => new(this);

    internal readonly struct Awaiter(SimulatedSingleConsumerAsyncWorker worker) : ICriticalNotifyCompletion
    {
        public bool IsCompleted => false;
        public void OnCompleted(Action continuation) => worker.AddWaiter(continuation);
        public void UnsafeOnCompleted(Action continuation) => worker.AddWaiter(continuation);
        public void GetResult() { }
    }
}
