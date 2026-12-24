using BenchmarkDotNet.Engines;
using Proto.Utilities.Benchmark;

namespace AsyncNonKeyedLockBenchmarks;

// Runs long-lived async worker loops on AsyncBenchmarkThreadHelper's threads, continuing each loop on every execution
// the same way BenchmarkDotNet continues its own async workload loop. Each loop's async state machine is allocated once
// in GlobalSetup and reused for every execution, so the harness allocates nothing while it is measured,
// whichever thread completes a worker.
//
// A worker loop looks like this:
//
//     for (var isComplete = source.GetIsComplete(); !await isComplete; isComplete = source.SetResultAndGetIsComplete(default))
//     {
//         // One execution's work.
//     }
//
// wrapped in a try/catch that passes any exception to source.SetException, so it fails the execution.
internal sealed class WorkerLoops(int threads) : IDisposable
{
    // No async concurrency limit (-1), so a thread starts a queued action as soon as its own worker yields.
    private readonly AsyncBenchmarkThreadHelper _threadHelper = new(threads, -1);
    private readonly List<WorkloadValueTaskSource> _sources = [];
    private readonly List<ValueTask> _loops = [];

    // Starts a worker loop, which waits for its first execution. The first loops each get their own thread, up to the thread count.
    public void AddLoop(Func<WorkloadValueTaskSource, ValueTask> startLoop)
    {
        var source = new WorkloadValueTaskSource();
        _sources.Add(source);
        _loops.Add(startLoop(source));
        // Continue resumes the loop synchronously on the calling thread, so each execution starts on a helper thread.
        _threadHelper.Add(source.Continue);
    }

    // Adds an action that runs once per execution. Once every thread has a loop, it is queued,
    // so it runs on whichever thread is free first.
    public void AddAction(Func<ValueTask> action) => _threadHelper.Add(action);

    public ValueTask ExecuteAndWaitAsync() => _threadHelper.ExecuteAndWaitAsync();

    // Stops the threads and ends every loop. Call this from GlobalCleanup, after the last execution has completed.
    public void Dispose()
    {
        _threadHelper.Dispose();
        foreach (var source in _sources)
        {
            // The loop resumes synchronously and returns.
            source.Complete();
        }
        foreach (var loop in _loops)
        {
            if (!loop.IsCompleted)
            {
                throw new InvalidOperationException("A worker loop did not exit when it was completed.");
            }
            loop.GetAwaiter().GetResult();
        }
        _sources.Clear();
        _loops.Clear();
    }
}
