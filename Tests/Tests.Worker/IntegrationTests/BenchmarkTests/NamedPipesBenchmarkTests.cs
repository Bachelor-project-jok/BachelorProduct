using BachelorProduct.Contracts.NamedPipes;
using Tests.Worker.IntegrationTests;


namespace Tests.Worker.IntegrationTests.BenchmarkTests;


[Collection(WorkerBenchmarkCollection.Name)]
public sealed class NamedPipesBenchmarkTests(
    BenchmarkEchoEnabledWorkerFixture enabledWorker,
    BenchmarkDisabledWorkerFixture disabledWorker)
{
    [Fact]
    public async Task BenchmarkEcho_WhenEnabled_ReturnsBenchmarkCars()
    {
        var response = await enabledWorker.SendAsync(
            new WorkerPipeRequest { Operation = "BenchmarkEcho" });


        Assert.True(response.Success, response.Error);
        Assert.Equal(
            new[]
            {
                (101, "Benchmark Motors", "Compact", 24500, 2025),
                (102, "Benchmark Motors", "Touring", 38750, 2026),
                (103, "Northstar", "Electric", 51200, 2025)
            },
            response.Cars.Select(car =>
                (car.Id, car.Manufacturer, car.Name, car.Price, car.Year)));
    }


    [Fact]
    public async Task BenchmarkEcho_WhenDisabled_ReturnsError()
    {
        var response = await disabledWorker.SendAsync(
            new WorkerPipeRequest { Operation = "BenchmarkEcho" });


        Assert.False(response.Success);
        Assert.Equal("Unknown named-pipe operation 'BenchmarkEcho'.", response.Error);
    }
}
