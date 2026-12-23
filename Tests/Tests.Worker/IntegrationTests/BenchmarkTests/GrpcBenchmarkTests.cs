using BachelorProduct.Contracts.V1;
using Grpc.Core;
using Grpc.Net.Client;
using Tests.Worker.IntegrationTests;
using WorkerRpc = BachelorProduct.Contracts.V1.Worker;


namespace Tests.Worker.IntegrationTests.BenchmarkTests;


[Collection(WorkerBenchmarkCollection.Name)]
public sealed class GrpcBenchmarkTests(
    BenchmarkEchoEnabledWorkerFixture enabledWorker,
    BenchmarkDisabledWorkerFixture disabledWorker)
{
    [Fact]
    public async Task BenchmarkEcho_WhenEnabled_ReturnsBenchmarkCars()
    {
        using var channel = GrpcChannel.ForAddress(enabledWorker.GrpcAddress);
        var client = new WorkerRpc.WorkerClient(channel);


        var reply = await client.BenchmarkEchoAsync(
            new EmptyRequest(),
            deadline: DateTime.UtcNow.AddSeconds(10)).ResponseAsync;


        Assert.Equal(
            new[]
            {
                (101, "Benchmark Motors", "Compact", 24500, 2025),
                (102, "Benchmark Motors", "Touring", 38750, 2026),
                (103, "Northstar", "Electric", 51200, 2025)
            },
            reply.Cars.Select(car =>
                (car.Id, car.Manufacturer, car.Name, car.Price, car.Year)));
    }


    [Fact]
    public async Task BenchmarkEcho_WhenDisabled_ReturnsUnimplemented()
    {
        using var channel = GrpcChannel.ForAddress(disabledWorker.GrpcAddress);
        var client = new WorkerRpc.WorkerClient(channel);


        var exception = await Assert.ThrowsAsync<RpcException>(
            () => client.BenchmarkEchoAsync(
                new EmptyRequest(),
                deadline: DateTime.UtcNow.AddSeconds(10)).ResponseAsync);


        Assert.Equal(StatusCode.Unimplemented, exception.StatusCode);
        Assert.Equal("Benchmark operation is disabled.", exception.Status.Detail);
    }
}
