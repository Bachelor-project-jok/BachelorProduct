using BachelorProduct.Contracts.V1;


namespace BachelorProduct.Api.Services;


public interface IWorkerGrpcClient
{
    Task<GetItemsReply> GetItemsAsync(CancellationToken cancellationToken = default);
    Task<LoginReply> LoginAsync(
        string username,
        string password,
        CancellationToken cancellationToken = default);
}


public sealed class WorkerGrpcClient : IWorkerGrpcClient
{
    private readonly WorkerHost _workerHost;


    public WorkerGrpcClient(WorkerHost workerHost)
    {
        _workerHost = workerHost;
    }


    public Task<GetItemsReply> GetItemsAsync(
        CancellationToken cancellationToken = default)
    {
        return _workerHost.Client.GetItemsAsync(
            new EmptyRequest(),
            cancellationToken: cancellationToken).ResponseAsync;
    }


    public Task<LoginReply> LoginAsync(
        string username,
        string password,
        CancellationToken cancellationToken = default)
    {
        return _workerHost.Client.LoginAsync(
            new LoginRequest
            {
                Username = username,
                Password = password
            },
            cancellationToken: cancellationToken).ResponseAsync;
    }
}


