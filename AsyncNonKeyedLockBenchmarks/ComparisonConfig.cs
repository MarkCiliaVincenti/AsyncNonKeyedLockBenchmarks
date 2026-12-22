using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Jobs;

namespace AsyncNonKeyedLockBenchmarks;

public sealed class ComparisonConfig : ManualConfig
{
    public ComparisonConfig()
    {
        // Compare both versions in the same report. The first is the ratio baseline.
        AddJob(ForVersion("9.0.0").WithBaseline(true));
        AddJob(ForVersion("9.0.1-alpha.1"));
    }

    private static Job ForVersion(string version) => Job.MediumRun
        .WithMsBuildArguments($"/p:AsyncKeyedLockVersion={version}")
        .WithId($"v{version}");
}
