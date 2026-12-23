# Benchmarks for the AsyncKeyedLock library's AsyncNonKeyedLocker

[Latest benchmark results](https://markciliavincenti.github.io/AsyncNonKeyedLockBenchmarks/) | [Previous HTML reports](https://markciliavincenti.github.io/AsyncNonKeyedLockBenchmarks/history/) | [GitHub Actions runs](https://github.com/MarkCiliaVincenti/AsyncNonKeyedLockBenchmarks/actions/workflows/dotnet.yml)

Each benchmark uses one shared `AsyncNonKeyedLocker`. Setup creates the worker threads once. At the start of each batch, a barrier releases the workers together. Each worker repeatedly acquires the lock, performs the workload and releases the lock. Workers use `PoolingAsyncValueTaskMethodBuilder` to reduce allocations from the benchmark itself.

BenchmarkDotNet measures the whole batch of 10,000 acquisitions, including synchronising the workers. The single-worker case measures uncontended acquisitions.

| Acquisitions per worker | Concurrent workers | Total acquisitions |
| ---: | ---: | ---: |
| 10,000 | 1 | 10,000 |
| 1,000 | 10 | 10,000 |
| 100 | 100 | 10,000 |
| 10 | 1,000 | 10,000 |

Each configuration runs with 0, 1 and 5 deterministic GUID string reversals inside each acquisition. GitHub Actions runs the 12 workloads in parallel, comparing all configured AsyncKeyedLock versions on the same runner for each workload. Compare timings within a workload because runners can differ.

## Compare versions

Set the package versions in [ComparisonConfig.cs](AsyncNonKeyedLockBenchmarks/ComparisonConfig.cs). The first version is the baseline. Keep the project default in [the project file](AsyncNonKeyedLockBenchmarks/AsyncNonKeyedLockBenchmarks.csproj) aligned with the baseline.

Pushing to `comparison` runs [the comparison workflow](.github/workflows/comparison.yml). All versions must be available to the runner through NuGet. Download the reports from the workflow artifacts. These runs leave the published results from `master` unchanged.

## Run locally

Run all benchmarks with the .NET 11 SDK from the repository root.

```sh
dotnet run --project AsyncNonKeyedLockBenchmarks -c Release
```

To compare versions on one workload, run the following command.

```sh
dotnet run --project AsyncNonKeyedLockBenchmarks -c Release -- --filter '*GuidReversals: 0, Setting: (100, 100)*'
```
