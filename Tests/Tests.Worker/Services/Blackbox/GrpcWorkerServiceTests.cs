using BachelorProduct.Contracts.V1;
using BachelorProduct.Worker.Services;
using Grpc.Core;
using Microsoft.Extensions.Configuration;
using Moq;
// we need to alias the Car and User classes because they are also defined in proto
using Car = BachelorProduct.Contracts.Models.Car;
using User = BachelorProduct.Contracts.Models.User;


namespace Tests.Worker.Services.Blackbox
{
    public sealed class GrpcWorkerServiceTests
    {
        private readonly Mock<IFakedllService> _mockDllService;
        private readonly GrpcWorkerService _sut;


        public GrpcWorkerServiceTests()
        {
            _mockDllService = new Mock<IFakedllService>();
            _sut = CreateService();
        }


        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(3)]
        public async Task GetCars_ReturnsAllCarsWithEveryFieldMapped(int count)
        {
            var expectedCars = Enumerable.Range(1, count)
                .Select(id => new Car
                {
                    Id = id,
                    Manufacturer = $"Manufacturer {id}",
                    Name = $"Car {id}",
                    Price = id * 1000,
                    Year = 2020 + id
                })
                .ToArray();
            _mockDllService.Setup(service => service.GetAllCars()).ReturnsAsync(expectedCars);
            var context = new Mock<ServerCallContext>().Object;


            var reply = await _sut.GetCars(new EmptyRequest(), context);


            Assert.Equal(expectedCars.Length, reply.Cars.Count);
            for (var index = 0; index < expectedCars.Length; index++)
            {
                Assert.Equal(expectedCars[index].Id, reply.Cars[index].Id);
                Assert.Equal(expectedCars[index].Manufacturer, reply.Cars[index].Manufacturer);
                Assert.Equal(expectedCars[index].Name, reply.Cars[index].Name);
                Assert.Equal(expectedCars[index].Price, reply.Cars[index].Price);
                Assert.Equal(expectedCars[index].Year, reply.Cars[index].Year);
            }
        }


        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(3)]
        public async Task GetUsers_ReturnsAllUsersWithEveryReplyFieldMapped(int count)
        {
            var expectedUsers = Enumerable.Range(1, count)
                .Select(id => new User
                {
                    Id = id,
                    Username = $"user{id}",
                    Email = $"user{id}@example.com"
                })
                .ToArray();
            _mockDllService.Setup(service => service.GetAllUsers()).ReturnsAsync(expectedUsers);
            var context = new Mock<ServerCallContext>().Object;


            var reply = await _sut.GetUsers(new EmptyRequest(), context);


            Assert.Equal(expectedUsers.Length, reply.Users.Count);
            for (var index = 0; index < expectedUsers.Length; index++)
            {
                Assert.Equal(expectedUsers[index].Id, reply.Users[index].Id);
                Assert.Equal(expectedUsers[index].Username, reply.Users[index].Username);
                Assert.Equal(expectedUsers[index].Email, reply.Users[index].Email);
            }
        }


        [Fact]
        public async Task BenchmarkEcho_WhenEnabled_ReturnsExpectedBenchmarkCars()
        {
            var sut = CreateService(benchmarkingEnabled: true);
            var expectedCars = new[]
            {
                new Car { Id = 101, Manufacturer = "Benchmark Motors", Name = "Compact", Price = 24500, Year = 2025 },
                new Car { Id = 102, Manufacturer = "Benchmark Motors", Name = "Touring", Price = 38750, Year = 2026 },
                new Car { Id = 103, Manufacturer = "Northstar", Name = "Electric", Price = 51200, Year = 2025 }
            };
            var context = new Mock<ServerCallContext>().Object;


            var reply = await sut.BenchmarkEcho(new EmptyRequest(), context);


            Assert.Equal(expectedCars.Length, reply.Cars.Count);
            for (var index = 0; index < expectedCars.Length; index++)
            {
                Assert.Equal(expectedCars[index].Id, reply.Cars[index].Id);
                Assert.Equal(expectedCars[index].Manufacturer, reply.Cars[index].Manufacturer);
                Assert.Equal(expectedCars[index].Name, reply.Cars[index].Name);
                Assert.Equal(expectedCars[index].Price, reply.Cars[index].Price);
                Assert.Equal(expectedCars[index].Year, reply.Cars[index].Year);
            }
        }


        [Theory]
        [InlineData(false)]
        [InlineData(null)]
        public async Task BenchmarkEcho_WhenDisabledOrSettingMissing_ReturnsUnimplemented(bool? benchmarkingEnabled)
        {
            var sut = CreateService(benchmarkingEnabled);
            var context = new Mock<ServerCallContext>().Object;


            var exception = await Assert.ThrowsAsync<RpcException>(
                () => sut.BenchmarkEcho(new EmptyRequest(), context));


            Assert.Equal(StatusCode.Unimplemented, exception.StatusCode);
        }


        [Fact]
        public async Task Login_WhenRequestIsNull_ThrowsArgumentNullException()
        {
            var context = new Mock<ServerCallContext>().Object;


            await Assert.ThrowsAsync<ArgumentNullException>("request",
                () => _sut.Login(null!, context));
        }


        [Theory]
        [InlineData("username", false)]
        [InlineData("password", false)]
        [InlineData("username", true)]
        [InlineData("password", true)]
        public async Task Login_WhenCredentialValidationFails_ReturnsInvalidArgument(
            string parameterName, bool argumentIsNull)
        {
            var request = new LoginRequest { Username = "alice", Password = "password" };
            ArgumentException validationException = argumentIsNull
                ? new ArgumentNullException(parameterName, "Internal validation details.")
                : new ArgumentException("Internal validation details.", parameterName);
            var userId = 0;
            var email = string.Empty;
            _mockDllService.Setup(service => service.Login(
                    request.Username, request.Password, out userId, out email))
                .Throws(validationException);
            var context = new Mock<ServerCallContext>().Object;


            var exception = await Assert.ThrowsAsync<RpcException>(
                () => _sut.Login(request, context));


            Assert.Equal(StatusCode.InvalidArgument, exception.StatusCode);
            Assert.Equal("Invalid login input.", exception.Status.Detail);
        }


        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task Login_WhenFailureIsNotCredentialValidation_PropagatesException(bool missingDll)
        {
            var request = new LoginRequest { Username = "alice", Password = "password" };
            Exception dependencyException = missingDll
                ? new DllNotFoundException("fakedll.dll")
                : new ArgumentException("Unrelated failure.", "other");
            var userId = 0;
            var email = string.Empty;
            _mockDllService.Setup(service => service.Login(
                    request.Username, request.Password, out userId, out email))
                .Throws(dependencyException);
            var context = new Mock<ServerCallContext>().Object;


            var exception = await Assert.ThrowsAsync(dependencyException.GetType(),
                () => _sut.Login(request, context));


            Assert.Same(dependencyException, exception);
        }


        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task Login_WhenCredentialsAreWellFormed_ReturnsAuthenticationResult(bool authenticated)
        {
            var request = new LoginRequest { Username = "alice", Password = "password" };
            var userId = authenticated ? 42 : 0;
            var email = authenticated ? "alice@example.com" : string.Empty;
            _mockDllService.Setup(service => service.Login(
                    request.Username, request.Password, out userId, out email))
                .Returns(authenticated);
            var context = new Mock<ServerCallContext>().Object;


            var reply = await _sut.Login(request, context);


            Assert.Equal(authenticated, reply.Authenticated);
            Assert.Equal(userId, reply.UserId);
            Assert.Equal(email, reply.Email);
        }


        private GrpcWorkerService CreateService(bool? benchmarkingEnabled = null)
        {
            var settings = new Dictionary<string, string?>();
            if (benchmarkingEnabled.HasValue)
            {
                settings["Worker:BenchmarkingEnabled"] = benchmarkingEnabled.Value.ToString();
            }


            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(settings)
                .Build();
            return new GrpcWorkerService(_mockDllService.Object, configuration);
        }
    }
}





