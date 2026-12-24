# Benchmarks for the AsyncKeyedLock library's AsyncNonKeyedLocker

[Latest benchmark results](https://markciliavincenti.github.io/AsyncNonKeyedLockBenchmarks/) | [Previous HTML reports](https://markciliavincenti.github.io/AsyncNonKeyedLockBenchmarks/history/) | [GitHub Actions runs](https://github.com/MarkCiliaVincenti/AsyncNonKeyedLockBenchmarks/actions/workflows/dotnet.yml)

Each benchmark uses one shared lock. `AsyncBenchmarkThreadHelper` starts the threads once in global setup and releases them together for each invocation. Each thread runs one worker, which repeatedly acquires and releases the lock. Like BenchmarkDotNet's own async benchmark loop, each worker is a long-lived async loop, started in global setup and continued on its thread for each invocation, so the harness allocates nothing and the reported allocations are the lock's own. ProtoPromise's worker is an `async Promise`, the others are `async ValueTask`. BenchmarkDotNet measures the entire invocation, including waking the threads.

`Setting` is (acquisitions per thread, threads):

| Threads | Acquisitions per thread | Total acquisitions |
| ---: | ---: | ---: |
| 1 | 16 | 16 |
| 2 | 8 | 16 |
| 4 | 4 | 16 |

Each configuration runs with `DoAsyncWork` false and true. When it's false, the critical section is empty. When it's true, the lock holder awaits simulated async work that supports only one consumer at a time, and one of the benchmark threads completes it once its own worker has yielded, so the lock is held across an asynchronous gap. GitHub Actions runs the 6 workloads in parallel, comparing all five implementations on the same runner for each workload. Compare timings within a workload because runners can differ.

`HarnessOverhead` measures the harness alone: the same threads and worker loops with an empty critical section and no lock, for each `Setting`. Compare its time with a lock's time in the same setting to see how much of it is harness overhead. It allocates nothing. It runs only locally, not in GitHub Actions.

## Run locally

Run all benchmarks with the .NET 11 SDK from the repository root.

```sh
dotnet run --project AsyncNonKeyedLockBenchmarks -c Release
```

For a quick smoke test of all five locks, use a single workload and BenchmarkDotNet's dry job.

```sh
dotnet run --project AsyncNonKeyedLockBenchmarks -c Release -- --filter '*DoAsyncWork: False, Setting: (4, 4)*' --job Dry
```

To run only the harness overhead baseline:

```sh
dotnet run --project AsyncNonKeyedLockBenchmarks -c Release -- --filter '*HarnessOverhead*'
```

## Solutions tested
1. AsyncNonKeyedLocker (from [AsyncKeyedLock](https://github.com/MarkCiliaVincenti/AsyncKeyedLock))
2. AsyncLock (from [AsyncUtilities](https://github.com/i3arnon/AsyncUtilities) by Bar Arnon)
3. AsyncLock (from [NeoSmart.AsyncLock](https://github.com/neosmart/AsyncLock) by Mahmoud Al-Qudsi)
4. AsyncLock (from [Nito.AsyncEx.Coordination](https://github.com/StephenCleary/AsyncEx) by Stephen Cleary)
5. AsyncLock (from [ProtoPromise](https://github.com/timcassell/ProtoPromise) by Tim Cassell)
