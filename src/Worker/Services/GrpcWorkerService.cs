using BachelorProduct.Contracts.V1;
using BachelorProduct.Worker.Natives;
using Grpc.Core;

namespace BachelorProduct.Worker.Services
{
    public class GrpcWorkerService : Contracts.V1.Worker.WorkerBase
    {
        private readonly IFakedllService _fakedllService;
        public GrpcWorkerService(IFakedllService fakedllService)
        {
            _fakedllService = fakedllService;
        }

        public override async Task<GetItemsReply> GetItems(EmptyRequest request, Grpc.Core.ServerCallContext context)
        {
            var cars = await _fakedllService.GetAllCars();
            var reply = new GetItemsReply();

            foreach (var item in cars)
            {
                reply.Cars.Add(new Car
                {
                    Id = item.Id,
                    Manufacturer = item.Manufacturer,
                    Name = item.Name,
                    Price = item.Price,
                    Year = item.Year
                });
            }

            return reply;
        }

        public override Task<LoginReply> Login(LoginRequest request, ServerCallContext context)
        {
            bool authenticated = _fakedllService.Login(request.Username, request.Password, out int userId, out string email);

            var reply = new LoginReply
            {
                Authenticated = authenticated,
                UserId = userId,
                Email = email
            };

            return Task.FromResult(reply);
        }
    }
}
