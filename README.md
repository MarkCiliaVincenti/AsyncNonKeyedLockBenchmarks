# Benchmarks for the AsyncKeyedLock library's AsyncNonKeyedLocker

[Latest benchmark results](https://markciliavincenti.github.io/AsyncNonKeyedLockBenchmarks/) | [Previous HTML reports](https://markciliavincenti.github.io/AsyncNonKeyedLockBenchmarks/history/) | [GitHub Actions runs](https://github.com/MarkCiliaVincenti/AsyncNonKeyedLockBenchmarks/actions/workflows/dotnet.yml)

Each benchmark uses one shared lock. Each worker runs on its own thread, and all the threads are released together so the workers contend for the lock at once. Workers use `PoolingAsyncValueTaskMethodBuilder` to keep their own allocations out of the results. Each worker repeatedly acquires the lock, performs the workload and releases the lock. BenchmarkDotNet measures the entire batch, including worker startup and completion.

| Acquisitions per worker | Concurrent workers | Total acquisitions |
| ---: | ---: | ---: |
| 10,000 | 1 | 10,000 |
| 1,000 | 10 | 10,000 |
| 100 | 100 | 10,000 |
| 10 | 1,000 | 10,000 |

Each configuration runs with 0, 1 and 5 deterministic GUID string reversals inside each acquisition. GitHub Actions runs the 12 workloads in parallel, comparing all five implementations on the same runner for each workload. Compare timings within a workload because runners can differ.

## Run locally

Run all benchmarks with the .NET 10 SDK from the repository root.

```sh
dotnet run --project AsyncNonKeyedLockBenchmarks -c Release
```

For a quick smoke test of all five locks, use a single workload and BenchmarkDotNet's dry job.

```sh
dotnet run --project AsyncNonKeyedLockBenchmarks -c Release -- --filter '*GuidReversals: 0, Setting: (200, 100)*' --job Dry
```

## Solutions tested
1. AsyncNonKeyedLocker (from [AsyncKeyedLock](https://github.com/MarkCiliaVincenti/AsyncKeyedLock))
2. AsyncLock (from [AsyncUtilities](https://github.com/i3arnon/AsyncUtilities) by Bar Arnon)
3. AsyncLock (from [NeoSmart.AsyncLock](https://github.com/neosmart/AsyncLock) by Mahmoud Al-Qudsi)
4. AsyncLock (from [Nito.AsyncEx.Coordination](https://github.com/StephenCleary/AsyncEx) by Stephen Cleary)
5. AsyncLock (from [ProtoPromise](https://github.com/timcassell/ProtoPromise) by Tim Cassell)
