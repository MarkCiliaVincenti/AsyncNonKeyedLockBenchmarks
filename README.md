# Benchmarks for the AsyncKeyedLock library's AsyncNonKeyedLocker

[Latest benchmark results](https://markciliavincenti.github.io/AsyncNonKeyedLockBenchmarks/) | [Previous HTML reports](https://markciliavincenti.github.io/AsyncNonKeyedLockBenchmarks/history/) | [GitHub Actions runs](https://github.com/MarkCiliaVincenti/AsyncNonKeyedLockBenchmarks/actions/workflows/dotnet.yml)

Each benchmark uses one shared lock. The first worker holds it until every worker has attempted acquisition. Each worker then repeatedly acquires the lock, performs the workload and releases the lock. BenchmarkDotNet measures the entire batch, including worker startup and completion.

| Acquisitions per worker | Concurrent workers | Total acquisitions |
| ---: | ---: | ---: |
| 200 | 100 | 20,000 |
| 200 | 10,000 | 2,000,000 |
| 10,000 | 100 | 1,000,000 |

Each configuration runs with 0, 1 and 5 deterministic GUID string reversals inside each acquisition. GitHub Actions runs the nine workloads in parallel, comparing both AsyncKeyedLock package versions on the same runner for each workload. Compare timings within a workload because runners can differ.

## Compare versions

Set the two package versions in [ComparisonConfig.cs](AsyncNonKeyedLockBenchmarks/ComparisonConfig.cs). The first version is the baseline. Keep the project default in [the project file](AsyncNonKeyedLockBenchmarks/AsyncNonKeyedLockBenchmarks.csproj) aligned with the baseline.

Pushing to `comparison` runs [the comparison workflow](.github/workflows/comparison.yml). Both versions must be available to the runner through NuGet. Download the reports from the workflow artifacts. These runs leave the published results from `master` unchanged.

## Run locally

Run all benchmarks with the .NET 10 SDK from the repository root.

```sh
dotnet run --project AsyncNonKeyedLockBenchmarks -c Release
```

To compare both versions on one workload, run the following command.

```sh
dotnet run --project AsyncNonKeyedLockBenchmarks -c Release -- --filter '*GuidReversals: 0, Setting: (200, 100)*'
```
