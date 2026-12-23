using BachelorProduct.Contracts.V1;
using BachelorProduct.Worker.Natives;
using Grpc.Core;

namespace BachelorProduct.Worker.Services
{
    public class GrpcWorkerService : Contracts.V1.Worker.WorkerBase
    {
        private readonly IFakedllService _fakedllService;
        private readonly IConfiguration _configuration;
        public GrpcWorkerService(IFakedllService fakedllService, IConfiguration configuration)
        {
            _fakedllService = fakedllService;
            _configuration = configuration;
        }

        public override Task<GetCarsReply> BenchmarkEcho(EmptyRequest request, ServerCallContext context)
        {
            if (!BenchmarkEchoData.Enabled(_configuration))
                throw new RpcException(new Status(StatusCode.Unimplemented, "Benchmark operation is disabled."));
            var reply = new GetCarsReply();
            foreach (var item in BenchmarkEchoData.Cars)
                reply.Cars.Add(new Car { Id = item.Id, Manufacturer = item.Manufacturer, Name = item.Name, Price = item.Price, Year = item.Year });
            return Task.FromResult(reply);
        }

        public override async Task<GetCarsReply> GetCars(EmptyRequest request, ServerCallContext context)
        {
            var cars = await _fakedllService.GetAllCars();
            var reply = new GetCarsReply();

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

        public override async Task<GetUsersReply> GetUsers(EmptyRequest request, ServerCallContext context)
        {
            var users = await _fakedllService.GetAllUsers();
            var reply = new GetUsersReply();


            foreach (var item in users)
            {
                reply.Users.Add(new User
                {
                    Id = item.Id,
                    Username = item.Username,
                    Email = item.Email
                });
            }

            return reply;
        }


        /// <exception cref="ArgumentNullException">The request is null.</exception>
        /// <exception cref="RpcException">Credential validation failed with status InvalidArgument.</exception>
        public override Task<LoginReply> Login(LoginRequest request, ServerCallContext context)
        {
            ArgumentNullException.ThrowIfNull(request);

            bool authenticated;
            int userId;
            string email;
            string role;
            try
            {
                authenticated = _fakedllService.Login(request.Username, request.Password, out userId, out email, out role);
            }
            catch (ArgumentException exception) when (exception.ParamName is "username" or "password")
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, "Invalid login input."));
            }

            var reply = new LoginReply
            {
                Authenticated = authenticated,
                UserId = userId,
                Email = email,
                Role = role
            };

            return Task.FromResult(reply);
        }
    }
}  
