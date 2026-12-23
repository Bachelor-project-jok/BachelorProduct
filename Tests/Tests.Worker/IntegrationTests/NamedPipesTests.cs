using BachelorProduct.Contracts.NamedPipes;


namespace Tests.Worker.IntegrationTests;


[Collection(WorkerIntegrationCollection.Name)]
public sealed class NamedPipesTests(WorkerFixture worker)
{
    [Fact]
    public async Task GetCars_ReturnsCarsFromRunningWorker()
    {
        var response = await worker.SendAsync(new WorkerPipeRequest { Operation = "GetCars" });


        Assert.True(response.Success, response.Error);
        Assert.Equal(
            new[]
            {
                (1, "Audi", "A4", 200000, 2023),
                (2, "BMW", "X5", 250000, 2020),
                (3, "Chevrolet", "Camaro", 300000, 2021)
            },
            response.Cars.Select(car =>
                (car.Id, car.Manufacturer, car.Name, car.Price, car.Year)));
    }


    [Fact]
    public async Task GetUsers_ReturnsUsersFromRunningWorker()
    {
        var response = await worker.SendAsync(new WorkerPipeRequest { Operation = "GetUsers" });


        Assert.True(response.Success, response.Error);
        Assert.Equal(
            new[]
            {
                (13548472, "user1", "user1@example.com"),
                (27253840, "user2", "user2@example.com"),
                (39362830, "user3", "user3@example.com")
            },
            response.Users.Select(user =>
                (user.Id, user.Username, user.Email)));
    }


    [Fact]
    public async Task WrongOperation_ReturnsError()
    {
        var response = await worker.SendAsync(new WorkerPipeRequest { Operation = "WrongOperation" });


        Assert.False(response.Success);
        Assert.Equal("Unknown named-pipe operation 'WrongOperation'.", response.Error);
    }


    [Theory]
    [InlineData("user1", "password1", "admin")]
    [InlineData("user2", "password2", "user")]
    [InlineData("user3", "password3", "user")]
    public async Task Login_ReturnsAuthenticated(string username, string password, string role)
    {
        var response = await worker.SendAsync(new WorkerPipeRequest
        {
            Operation = "Login",
            Username = username,
            Password = password
        });


        Assert.True(response.Authenticated);
        Assert.Equal(username + "@example.com", response.Email);
        Assert.Equal(role, response.Role);
    }


    [Theory]
    [InlineData("wronguser", "wrongpassword")]
    [InlineData("user1", "wrongpassword")]
    public async Task LoginWrongCredentials_ReturnsEmptyRole(string username, string password)
    {
        var response = await worker.SendAsync(new WorkerPipeRequest
        {
            Operation = "Login",
            Username = username,
            Password = password
        });


        Assert.True(response.Success, response.Error);
        Assert.False(response.Authenticated);
        Assert.Equal(0, response.UserId);
        Assert.Equal(string.Empty, response.Email);
        Assert.Equal(string.Empty, response.Role);
    }


    [Theory]
    [InlineData("", "password1")]
    [InlineData("user2", "")]
    [InlineData("", "")]
    public async Task LoginEmptyCredentials_ReturnsError(string username, string password)
    {
        var response = await worker.SendAsync(new WorkerPipeRequest
        {
            Operation = "Login",
            Username = username,
            Password = password
        });


        Assert.Equal(string.Empty, response.Email);
        Assert.Equal(0, response.UserId);
        Assert.False(response.Authenticated);
    }
}