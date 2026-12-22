using BachelorProduct.Contracts.V1;
using BachelorProduct.Worker.Services;
using Grpc.Core;
using Microsoft.Extensions.Configuration;
using Moq;
using Car = BachelorProduct.Contracts.Models.Car;
using User = BachelorProduct.Contracts.Models.User;


namespace Tests.Worker.Services.Whitebox;


public sealed class GrpcWorkerServiceTests
{
    private readonly Mock<IFakedllService> _mockDllService;
    private readonly GrpcWorkerService _sut;
    private readonly ServerCallContext _context;


    public GrpcWorkerServiceTests()
    {
        _mockDllService = new Mock<IFakedllService>(MockBehavior.Strict);
        _sut = CreateService();
        _context = new Mock<ServerCallContext>().Object;
    }


    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task GetCars_EachInvocationCallsOnlyGetAllCars(int invocationCount)
    {
        _mockDllService.Setup(service => service.GetAllCars())
            .ReturnsAsync(Array.Empty<Car>());


        for (var index = 0; index < invocationCount; index++)
        {
            await _sut.GetCars(new EmptyRequest(), _context);
        }


        _mockDllService.Verify(service => service.GetAllCars(), Times.Exactly(invocationCount));
        _mockDllService.VerifyNoOtherCalls();
    }


    [Fact]
    public async Task GetCars_WhenDependencyThrows_PropagatesExceptionWithoutRetrying()
    {
        var dependencyException = new InvalidOperationException("Car retrieval failed.");
        _mockDllService.Setup(service => service.GetAllCars()).ThrowsAsync(dependencyException);


        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.GetCars(new EmptyRequest(), _context));


        Assert.Same(dependencyException, exception);
        _mockDllService.Verify(service => service.GetAllCars(), Times.Once);
        _mockDllService.VerifyNoOtherCalls();
    }


    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task GetUsers_EachInvocationCallsOnlyGetAllUsers(int invocationCount)
    {
        _mockDllService.Setup(service => service.GetAllUsers())
            .ReturnsAsync(Array.Empty<User>());


        for (var index = 0; index < invocationCount; index++)
        {
            await _sut.GetUsers(new EmptyRequest(), _context);
        }


        _mockDllService.Verify(service => service.GetAllUsers(), Times.Exactly(invocationCount));
        _mockDllService.VerifyNoOtherCalls();
    }


    [Fact]
    public async Task GetUsers_WhenDependencyThrows_PropagatesExceptionWithoutRetrying()
    {
        var dependencyException = new InvalidOperationException("User retrieval failed.");
        _mockDllService.Setup(service => service.GetAllUsers()).ThrowsAsync(dependencyException);


        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.GetUsers(new EmptyRequest(), _context));


        Assert.Same(dependencyException, exception);
        _mockDllService.Verify(service => service.GetAllUsers(), Times.Once);
        _mockDllService.VerifyNoOtherCalls();
    }


    [Fact]
    public async Task Login_WhenRequestIsNull_DoesNotCallDependency()
    {
        await Assert.ThrowsAsync<ArgumentNullException>("request",
            () => _sut.Login(null!, _context));


        _mockDllService.VerifyNoOtherCalls();
    }


    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 1)]
    [InlineData(true, 2)]
    [InlineData(false, 2)]
    public async Task Login_EachInvocationForwardsUnchangedCredentialsExactlyOnce(
        bool authenticated, int invocationCount)
    {
        var request = new LoginRequest { Username = " alice ", Password = " password " };
        var userId = authenticated ? 42 : 0;
        var email = authenticated ? "alice@example.com" : string.Empty;
        _mockDllService.Setup(service => service.Login(
                request.Username, request.Password, out userId, out email))
            .Returns(authenticated);


        for (var index = 0; index < invocationCount; index++)
        {
            await _sut.Login(request, _context);
        }


        _mockDllService.Verify(service => service.Login(
            request.Username, request.Password, out userId, out email), Times.Exactly(invocationCount));
        _mockDllService.VerifyNoOtherCalls();
    }


    [Theory]
    [InlineData("username")]
    [InlineData("password")]
    public async Task Login_WhenCredentialValidationFails_TranslatesExceptionWithoutRetrying(
        string parameterName)
    {
        var request = new LoginRequest { Username = "alice", Password = "password" };
        var userId = 0;
        var email = string.Empty;
        _mockDllService.Setup(service => service.Login(
                request.Username, request.Password, out userId, out email))
            .Throws(new ArgumentException("Invalid input.", parameterName));


        var exception = await Assert.ThrowsAsync<RpcException>(
            () => _sut.Login(request, _context));


        Assert.Equal(StatusCode.InvalidArgument, exception.StatusCode);
        _mockDllService.Verify(service => service.Login(
            request.Username, request.Password, out userId, out email), Times.Once);
        _mockDllService.VerifyNoOtherCalls();
    }


    [Theory]
    [InlineData(null)]
    [InlineData("other")]
    public async Task Login_WhenArgumentExceptionIsNotForCredentials_PropagatesWithoutRetrying(
        string? parameterName)
    {
        var request = new LoginRequest { Username = "alice", Password = "password" };
        var dependencyException = new ArgumentException("Unrelated failure.", parameterName);
        var userId = 0;
        var email = string.Empty;
        _mockDllService.Setup(service => service.Login(
                request.Username, request.Password, out userId, out email))
            .Throws(dependencyException);


        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => _sut.Login(request, _context));


        Assert.Same(dependencyException, exception);
        _mockDllService.Verify(service => service.Login(
            request.Username, request.Password, out userId, out email), Times.Once);
        _mockDllService.VerifyNoOtherCalls();
    }


    [Fact]
    public async Task Login_WhenDllIsMissing_PropagatesExceptionWithoutRetrying()
    {
        var request = new LoginRequest { Username = "alice", Password = "password" };
        var dependencyException = new DllNotFoundException("fakedll.dll");
        var userId = 0;
        var email = string.Empty;
        _mockDllService.Setup(service => service.Login(
                request.Username, request.Password, out userId, out email))
            .Throws(dependencyException);


        var exception = await Assert.ThrowsAsync<DllNotFoundException>(
            () => _sut.Login(request, _context));


        Assert.Same(dependencyException, exception);
        _mockDllService.Verify(service => service.Login(
            request.Username, request.Password, out userId, out email), Times.Once);
        _mockDllService.VerifyNoOtherCalls();
    }


    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [InlineData(null)]
    public async Task BenchmarkEcho_DoesNotCallFakedllService(bool? benchmarkingEnabled)
    {
        var sut = CreateService(benchmarkingEnabled);


        if (benchmarkingEnabled == true)
        {
            await sut.BenchmarkEcho(new EmptyRequest(), _context);
        }
        else
        {
            await Assert.ThrowsAsync<RpcException>(
                () => sut.BenchmarkEcho(new EmptyRequest(), _context));
        }


        _mockDllService.VerifyNoOtherCalls();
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



