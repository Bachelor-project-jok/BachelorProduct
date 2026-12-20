using BachelorProduct.Contracts.V1;

namespace BachelorProduct.Api.Services
{
    public interface IWorkerClient
    {
        Task<GetItemsReply> GetItemsAsync(CancellationToken cancellationToken = default);
        Task<GetUsersReply> GetUsersAsync(CancellationToken cancellationToken = default);
        Task<LoginReply> LoginAsync(string username, string password, CancellationToken cancellationToken = default);
        Task<GetItemsReply> BenchmarkEchoAsync(CancellationToken cancellationToken = default);
    }
}
