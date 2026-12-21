using BachelorProduct.Contracts.V1;

namespace BachelorProduct.Api.Services;

public sealed class WorkerGrpcClient : IWorkerClient
{
    private readonly Worker.WorkerClient _client;

    public WorkerGrpcClient(Worker.WorkerClient client)
    {
        _client = client;
    }

    public Task<GetCarsReply> GetCarsAsync(
        CancellationToken cancellationToken = default)
    {
        return _client.GetCarsAsync(
            new EmptyRequest(),
            cancellationToken: cancellationToken).ResponseAsync;
    }

    public Task<GetUsersReply> GetUsersAsync(
        CancellationToken cancellationToken = default)
    {
        return _client.GetUsersAsync(
            new EmptyRequest(),
            cancellationToken: cancellationToken).ResponseAsync;
    }

    public Task<LoginReply> LoginAsync(
        string username,
        string password,
        CancellationToken cancellationToken = default)
    {
        return _client.LoginAsync(
            new LoginRequest
            {
                Username = username,
                Password = password
            },
            cancellationToken: cancellationToken).ResponseAsync;
    }

    public Task<GetCarsReply> BenchmarkEchoAsync(CancellationToken cancellationToken = default) =>
        _client.BenchmarkEchoAsync(new EmptyRequest(), cancellationToken: cancellationToken).ResponseAsync;
}
