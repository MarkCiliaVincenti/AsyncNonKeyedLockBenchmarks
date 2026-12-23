# Comparing AsyncNonKeyedLocker versions

The `comparison` branch benchmarks `AsyncNonKeyedLocker` across multiple versions of [AsyncKeyedLock](https://github.com/MarkCiliaVincenti/AsyncKeyedLock). For comparisons with other libraries, see the [published benchmarks](https://markciliavincenti.github.io/AsyncNonKeyedLockBenchmarks/).

## How the benchmarks work

All workers share one `AsyncNonKeyedLocker`. The first worker holds the lock until every worker has attempted its first acquisition. The single-worker case skips this wait and measures uncontended acquisitions.

| Acquisitions per worker | Concurrent workers | Total acquisitions |
| ---: | ---: | ---: |
| 100,000 | 1 | 100,000 |
| 10,000 | 10 | 100,000 |
| 1,000 | 100 | 100,000 |
| 100 | 1,000 | 100,000 |

Each configuration runs with 0, 1 and 5 deterministic GUID string reversals inside each acquisition.

Setup creates the shared locker and allocates the worker array. BenchmarkDotNet measures the whole batch, including starting the workers and waiting for them to finish. Each worker calls its locker directly and uses `PoolingAsyncValueTaskMethodBuilder` to reduce allocations from the benchmark itself.

## Running the comparison

Set the package versions in [Benchmarks.cs](AsyncNonKeyedLockBenchmarks/Benchmarks.cs). The first version is the baseline. Keep the default version in [the project file](AsyncNonKeyedLockBenchmarks/AsyncNonKeyedLockBenchmarks.csproj) aligned with it.

Pushing to `comparison` runs the [comparison workflow](.github/workflows/comparison.yml). Each GUID reversal count gets its own runner, which runs all four worker counts for every version. Compare versions within the same workload because runners can differ. The reports are available as [workflow artifacts](https://github.com/MarkCiliaVincenti/AsyncNonKeyedLockBenchmarks/actions/workflows/comparison.yml).

To run the comparison locally with the .NET 11 SDK, run the following command from the repository root.

```sh
dotnet run --project AsyncNonKeyedLockBenchmarks -c Release
```

To compare versions on one workload, use a filter.

```sh
dotnet run --project AsyncNonKeyedLockBenchmarks -c Release -- --filter '*GuidReversals: 0, Setting: (1000, 100)*'
```
