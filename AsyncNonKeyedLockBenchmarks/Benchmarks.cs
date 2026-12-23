using AsyncKeyedLock;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Jobs;
using System.Runtime.CompilerServices;

namespace AsyncNonKeyedLockBenchmarks
{
    [Config(typeof(Config))]
    [MemoryDiagnoser]
    [JsonExporterAttribute.Full]
    [JsonExporterAttribute.FullCompressed]
    public class Benchmarks
    {
        private class Config : ManualConfig
        {
            public Config()
            {
                if (Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true" &&
                    Environment.GetEnvironmentVariable("BENCHMARK_FILTER") is string filter)
                {
                    AddFilter(new BenchmarkDotNet.Filters.GlobFilter([filter]));
                }

                string[] targetVersions = [
                    "9.0.0",
                    "9.0.1-alpha.1",
                    "9.0.1-alpha.2",
                ];

                AddJob(Job.MediumRun
                    .WithMsBuildArguments($"/p:AsyncKeyedLockVersion={targetVersions[0]}")
                    .WithId($"v{targetVersions[0]}")
                    .WithBaseline(true) // Set the first target version as the baseline
                );

                for (int i = 1; i < targetVersions.Length; i++)
                {
                    AddJob(Job.MediumRun
                        .WithMsBuildArguments($"/p:AsyncKeyedLockVersion={targetVersions[i]}")
                        .WithId($"v{targetVersions[i]}")
                    );
                }
            }
        }

        [ParamsSource(nameof(Configurations))]
        public (int OperationsPerWorker, int Contention) Setting { get; set; }
        public (int OperationsPerWorker, int Contention)[] Configurations { get; } =
        {
            (100_000, 1),
            (10_000, 10),
            (1_000, 100),
            (100, 1_000)
        };

        [Params(0, 1, 5)] public int GuidReversals { get; set; }

        private BenchmarkWorkload Workload { get; set; } = null!;
        private AsyncNonKeyedLocker _locker = null!;

        [AsyncMethodBuilder(typeof(PoolingAsyncValueTaskMethodBuilder))]
        private async ValueTask RunNonKeyedWorker(int operationsPerWorker, Task start)
        {
            for (int i = 0; i < operationsPerWorker; i++)
            {
                using var releaser = await _locker.LockAsync().ConfigureAwait(false);
                if (i == 0)
                {
                    await start.ConfigureAwait(false);
                }
                Workload.Operation();
            }
        }

        [GlobalSetup(Target = nameof(AsyncNonKeyedLock))]
        public void SetupAsyncNonKeyedLock()
        {
            Workload = new(Setting, GuidReversals, RunNonKeyedWorker);
            _locker = new AsyncNonKeyedLocker();
        }

        [Benchmark(Description = "AsyncNonKeyedLocker")]
        public ValueTask AsyncNonKeyedLock() => Workload.Run();

        [GlobalCleanup]
        public void Cleanup()
        {
            _locker?.Dispose();
        }
    }
}
