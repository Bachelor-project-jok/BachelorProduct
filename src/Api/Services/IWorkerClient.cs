using BachelorProduct.Contracts.V1;

namespace BachelorProduct.Api.Services
{
    public interface IWorkerClient
    {
        Task<GetCarsReply> GetCarsAsync(CancellationToken cancellationToken = default);
        Task<GetUsersReply> GetUsersAsync(CancellationToken cancellationToken = default);
        Task<LoginReply> LoginAsync(string username, string password, CancellationToken cancellationToken = default);
        Task<GetCarsReply> BenchmarkEchoAsync(CancellationToken cancellationToken = default);
    }
}
