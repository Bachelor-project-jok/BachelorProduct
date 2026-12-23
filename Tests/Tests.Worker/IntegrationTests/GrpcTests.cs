using BachelorProduct.Contracts.V1;
using Grpc.Net.Client;
using Grpc.Core;
using WorkerRpc = BachelorProduct.Contracts.V1.Worker;

namespace Tests.Worker.IntegrationTests
{
    [Collection(WorkerIntegrationCollection.Name)]
    public sealed class GrpcTests(WorkerFixture worker)
    {
        [Theory]
        [InlineData("user1", "password1", "admin")]
        [InlineData("user2", "password2", "user")]
        [InlineData("user3", "password3", "user")]
        public async Task LoginAsAllUsers(string username, string password, string role)
        {
            using var channel = CreateWorkerChannel();
            var client = new WorkerRpc.WorkerClient(channel);
            var reply = await client.LoginAsync(new LoginRequest { Username = username, Password = password }, deadline: DateTime.UtcNow.AddSeconds(10));
            Assert.Equal(reply.Email, username + "@example.com");
            Assert.True(reply.Authenticated);
            Assert.Equal(role, reply.Role);
        }
        [Theory]
        [InlineData("wronguser", "wrongpassword")]
        [InlineData("wronguser", "password1")]
        [InlineData("user1", "wrongpassword")]
        public async Task LoginWrongCredentials(string username, string password)
        {
            using var channel = CreateWorkerChannel();
            var client = new WorkerRpc.WorkerClient(channel);
            var reply = await client.LoginAsync(new LoginRequest { Username = username, Password = password }, deadline: DateTime.UtcNow.AddSeconds(10));
            Assert.False(reply.Authenticated);
            Assert.Equal(0, reply.UserId);
            Assert.Equal(string.Empty, reply.Email);
            Assert.Equal(string.Empty, reply.Role);
        }

        [Theory]
        [InlineData("", "")]
        [InlineData("user1", "")]
        [InlineData("", "password1")]
        public async Task LoginEmptyCredentials(string username, string password)
        {
            using var channel = CreateWorkerChannel();
            var client = new WorkerRpc.WorkerClient(channel);
            var exception = await Assert.ThrowsAsync<RpcException>(() =>
            client.LoginAsync(
            new LoginRequest { Username = username, Password = password },
            deadline: DateTime.UtcNow.AddSeconds(10)).ResponseAsync);

            Assert.Equal(StatusCode.InvalidArgument, exception.StatusCode);
            Assert.Equal("Invalid login input.", exception.Status.Detail);
        }

        [Fact]
        public async Task GetCars_ReturnsAllFieldsFromNativeRecords()
        {
            using var channel = CreateWorkerChannel();
            var client = new WorkerRpc.WorkerClient(channel);
            var reply = await client.GetCarsAsync(new EmptyRequest(), deadline: DateTime.UtcNow.AddSeconds(10));

            Assert.Equal(
                [
                (1, "Audi", "A4", 200000, 2023),
                (2, "BMW", "X5", 250000, 2020),
                (3, "Chevrolet", "Camaro", 300000, 2021)
                ],
                reply.Cars.Select(car => (car.Id, car.Manufacturer, car.Name, car.Price, car.Year)));
        }

        [Fact]
        public async Task GetUsers_ReturnsAllFieldsFromNativeRecords()
        {
            using var channel = CreateWorkerChannel();
            var client = new WorkerRpc.WorkerClient(channel);
            var reply = await client.GetUsersAsync(new EmptyRequest(), deadline: DateTime.UtcNow.AddSeconds(10));

            Assert.Equal(
                new[]
                {
                (13548472, "user1", "user1@example.com"),
                (27253840, "user2", "user2@example.com"),
                (39362830, "user3", "user3@example.com")
                },
                reply.Users.Select(user => (user.Id, user.Username, user.Email)));
        }

        private GrpcChannel CreateWorkerChannel() => GrpcChannel.ForAddress(worker.GrpcAddress);
    }
}