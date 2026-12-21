using BachelorProduct.Worker.Services;


namespace Tests.Worker;


public class FakedllServiceTests
{
    [Fact]
    public async Task GetAllCars_ReturnsCarsFromNativeLibrary()
    {
        var cars = await new FakedllService().GetAllCars();


        Assert.Equal(3, cars.Count);
        Assert.Collection(
            cars,
            car =>
            {
                Assert.Equal(1, car.Id);
                Assert.Equal("Audi", car.Manufacturer);
                Assert.Equal("A4", car.Name);
                Assert.Equal(200000, car.Price);
                Assert.Equal(2023, car.Year);
            },
            car =>
            {
                Assert.Equal(2, car.Id);
                Assert.Equal("BMW", car.Manufacturer);
                Assert.Equal("X5", car.Name);
                Assert.Equal(250000, car.Price);
                Assert.Equal(2020, car.Year);
            },
            car =>
            {
                Assert.Equal(3, car.Id);
                Assert.Equal("Chevrolet", car.Manufacturer);
                Assert.Equal("Camaro", car.Name);
                Assert.Equal(300000, car.Price);
                Assert.Equal(2021, car.Year);
            });
    }


    [Fact]
    public async Task GetAllUsers_ReturnsUsersFromNativeLibrary()
    {
        var users = await new FakedllService().GetAllUsers();


        Assert.Equal(3, users.Count);
        Assert.Collection(
            users,
            user =>
            {
                Assert.Equal(13548472, user.Id);
                Assert.Equal("user1", user.Username);
                Assert.Equal("user1@example.com", user.Email);
            },
            user =>
            {
                Assert.Equal(27253840, user.Id);
                Assert.Equal("user2", user.Username);
                Assert.Equal("user2@example.com", user.Email);
            },
            user =>
            {
                Assert.Equal(39362830, user.Id);
                Assert.Equal("user3", user.Username);
                Assert.Equal("user3@example.com", user.Email);
            });
    }


    [Fact]
    public void Login_WithCorrectCredentials_ReturnsAuthenticatedUserDetails()
    {
        var service = new FakedllService();


        var authenticated = service.Login("user1", "password1", out var userId, out var email);


        Assert.True(authenticated);
        Assert.Equal(13548472, userId);
        Assert.Equal("user1@example.com", email);
    }


    [Fact]
    public void Login_WithWrongCredentials_ReturnsRejectedResult()
    {
        var service = new FakedllService();


        var authenticated = service.Login(
            "user1",
            "wrong-password",
            out var userId,
            out var email);


        Assert.False(authenticated);
        Assert.Equal(0, userId);
        Assert.Equal(string.Empty, email);
    }
}


