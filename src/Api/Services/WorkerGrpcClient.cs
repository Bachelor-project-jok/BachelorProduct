using BachelorProduct.Contracts.V1;

namespace BachelorProduct.Api.Services;

public sealed class WorkerGrpcClient : IWorkerClient
{
    private readonly WorkerHost? _workerHost;
    private readonly Worker.WorkerClient? _directClient;

    public WorkerGrpcClient(WorkerHost workerHost)
    {
        _workerHost = workerHost;
    }

    public WorkerGrpcClient(Worker.WorkerClient client) => _directClient = client;

    private Worker.WorkerClient Client => _directClient ?? _workerHost?.Client
        ?? throw new InvalidOperationException("No gRPC worker client is configured.");

    public Task<GetItemsReply> GetItemsAsync(
        CancellationToken cancellationToken = default)
    {
        return Client.GetItemsAsync(
            new EmptyRequest(),
            cancellationToken: cancellationToken).ResponseAsync;
    }

    public Task<GetUsersReply> GetUsersAsync(
        CancellationToken cancellationToken = default)
    {
        return Client.GetUsersAsync(
            new EmptyRequest(),
            cancellationToken: cancellationToken).ResponseAsync;
    }

    public Task<LoginReply> LoginAsync(
        string username,
        string password,
        CancellationToken cancellationToken = default)
    {
        return Client.LoginAsync(
            new LoginRequest
            {
                Username = username,
                Password = password
            },
            cancellationToken: cancellationToken).ResponseAsync;
    }

    public Task<GetItemsReply> BenchmarkEchoAsync(CancellationToken cancellationToken = default) =>
        Client.BenchmarkEchoAsync(new EmptyRequest(), cancellationToken: cancellationToken).ResponseAsync;
}
