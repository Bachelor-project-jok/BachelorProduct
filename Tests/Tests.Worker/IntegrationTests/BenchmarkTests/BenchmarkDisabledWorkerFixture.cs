using Tests.Worker.IntegrationTests;


namespace Tests.Worker.IntegrationTests.BenchmarkTests;


[CollectionDefinition("Worker benchmark", DisableParallelization = true)]
public sealed class WorkerBenchmarkCollection
    : ICollectionFixture<BenchmarkDisabledWorkerFixture>,
      ICollectionFixture<BenchmarkEchoEnabledWorkerFixture>
{
    public const string Name = "Worker benchmark";
}


public sealed class BenchmarkDisabledWorkerFixture : WorkerFixture
{
    protected override void ConfigureAdditionalEnvironment(
        IDictionary<string, string?> environment)
    {
        environment["Worker__BenchmarkingEnabled"] = "false";
    }
}


public sealed class BenchmarkEchoEnabledWorkerFixture : WorkerFixture
{
    protected override void ConfigureAdditionalEnvironment(
        IDictionary<string, string?> environment)
    {
        environment["Worker__BenchmarkingEnabled"] = "true";
    }
}
