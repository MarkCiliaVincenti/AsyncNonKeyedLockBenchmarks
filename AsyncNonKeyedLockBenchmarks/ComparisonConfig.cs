using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Jobs;

namespace AsyncNonKeyedLockBenchmarks;

public sealed class ComparisonConfig : ManualConfig
{
    public ComparisonConfig()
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
