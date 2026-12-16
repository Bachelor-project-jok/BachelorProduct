using BachelorProduct.Contracts.V1;
using BachelorProduct.Worker.Natives;
using Grpc.Core;
namespace BachelorProduct.Worker.Services
{
    public class WorkerService : Contracts.V1.Worker.WorkerBase
    {
        private readonly IFakedllService _fakedllService;
        public WorkerService(IFakedllService fakedllService)
        {
            _fakedllService = fakedllService;
        }

        public override async Task<GetItemsReply> GetItems(EmptyRequest request, Grpc.Core.ServerCallContext context)
        {
            var items = await _fakedllService.GetItemsAsync();
            var reply = new GetItemsReply();

            foreach (var item in items)
            {
                reply.Items.Add(new Item
                {
                    Name = item.Name,
                    Price = item.Price,
                    Id = item.Id
                });
            }

            return reply;
        }
        public override Task<LoginReply> Login(LoginRequest request, ServerCallContext context)
        {
            bool authenticated = _fakedllService.Login(request.Username, request.Password, out int userId, out Services.UserRole role);

            var reply = new LoginReply
            {
                Authenticated = authenticated,
                UserId = userId,
                Role = authenticated
                    ? role switch
                    {
                        UserRole.Admin => Contracts.V1.UserRole.Admin,
                        UserRole.User => Contracts.V1.UserRole.User,
                        UserRole.Guest => Contracts.V1.UserRole.Guest,
                        _ => Contracts.V1.UserRole.Unspecified
                    }
                    : Contracts.V1.UserRole.Unspecified
            };

            return Task.FromResult(reply);
        }
    }
}
