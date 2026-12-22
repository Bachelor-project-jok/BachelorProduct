using BachelorProduct.Worker.Natives;
using BachelorProduct.Worker.Services;
using Moq;
using System.Runtime.InteropServices;
using static Tests.Worker.Services.Helpers;


namespace Tests.Worker.Services.Whitebox;


public sealed class FakedllServiceTests
{
    private readonly Mock<IFakedllNative> _mockDll;
    private readonly FakedllService _sut;


    public FakedllServiceTests()
    {
        _mockDll = new Mock<IFakedllNative>(MockBehavior.Strict);
        _sut = new FakedllService(_mockDll.Object);
    }


    [Fact]
    public async Task GetAllCars_WhenDataPointerIsNull_DoesNotQueryCount()
    {
        _mockDll.Setup(dll => dll.GetDataFromDb()).Returns(IntPtr.Zero);


        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.GetAllCars());


        Assert.Equal("GetDataFromDb returned  a null pointer.", exception.Message);
        _mockDll.Verify(dll => dll.GetDataFromDb(), Times.Once);
        _mockDll.Verify(dll => dll.GetDataCount(), Times.Never);
    }


    [Fact]
    public async Task GetAllCars_WhenDataRetrievalThrows_DoesNotQueryCount()
    {
        var nativeException = new DllNotFoundException("fakedll.dll");
        _mockDll.Setup(dll => dll.GetDataFromDb()).Throws(nativeException);


        var exception = await Assert.ThrowsAsync<DllNotFoundException>(
            () => _sut.GetAllCars());


        Assert.Same(nativeException, exception);
        _mockDll.Verify(dll => dll.GetDataFromDb(), Times.Once);
        _mockDll.Verify(dll => dll.GetDataCount(), Times.Never);
    }


    [Fact]
    public async Task GetAllCars_WhenCalledRepeatedly_QueriesNativeDataOnEveryCall()
    {
        var pointer = Marshal.AllocHGlobal(1);
        try
        {
            _mockDll.Setup(dll => dll.GetDataFromDb()).Returns(pointer);
            _mockDll.Setup(dll => dll.GetDataCount()).Returns(0);


            await _sut.GetAllCars();
            await _sut.GetAllCars();


            _mockDll.Verify(dll => dll.GetDataFromDb(), Times.Exactly(2));
            _mockDll.Verify(dll => dll.GetDataCount(), Times.Exactly(2));
        }
        finally
        {
            Marshal.FreeHGlobal(pointer);
        }
    }


    [Fact]
    public async Task GetAllCars_WhenTwoRecordsExist_AdvancesPointerAndMapsEachRecord()
    {
        var firstCar = new NativeCar
        {
            Id = 42,
            Manufacturer = "Volvo",
            Name = "XC60",
            Price = 55000,
            Year = 2025
        };
        var secondCar = new NativeCar
        {
            Id = 73,
            Manufacturer = "Audi",
            Name = "A4",
            Price = 32000,
            Year = 2021
        };
        var itemSize = Marshal.SizeOf<NativeCar>();
        var pointer = Marshal.AllocHGlobal(itemSize * 2);
        try
        {
            Marshal.StructureToPtr(firstCar, pointer, false);
            Marshal.StructureToPtr(secondCar, IntPtr.Add(pointer, itemSize), false);
            _mockDll.Setup(dll => dll.GetDataFromDb()).Returns(pointer);
            _mockDll.Setup(dll => dll.GetDataCount()).Returns(2);


            var cars = await _sut.GetAllCars();


            Assert.Collection(cars,
                car =>
                {
                    Assert.Equal(firstCar.Id, car.Id);
                    Assert.Equal(firstCar.Manufacturer, car.Manufacturer);
                    Assert.Equal(firstCar.Name, car.Name);
                    Assert.Equal(firstCar.Price, car.Price);
                    Assert.Equal(firstCar.Year, car.Year);
                },
                car =>
                {
                    Assert.Equal(secondCar.Id, car.Id);
                    Assert.Equal(secondCar.Manufacturer, car.Manufacturer);
                    Assert.Equal(secondCar.Name, car.Name);
                    Assert.Equal(secondCar.Price, car.Price);
                    Assert.Equal(secondCar.Year, car.Year);
                });
            _mockDll.Verify(dll => dll.GetDataFromDb(), Times.Once);
            _mockDll.Verify(dll => dll.GetDataCount(), Times.Once);
        }
        finally
        {
            Marshal.FreeHGlobal(pointer);
        }
    }


    [Fact]
    public async Task GetAllCars_WhenCountIsNegative_ThrowsArgumentOutOfRangeException()
    {
        var pointer = Marshal.AllocHGlobal(1);
        try
        {
            _mockDll.Setup(dll => dll.GetDataFromDb()).Returns(pointer);
            _mockDll.Setup(dll => dll.GetDataCount()).Returns(-1);


            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
                () => _sut.GetAllCars());


            _mockDll.Verify(dll => dll.GetDataFromDb(), Times.Once);
            _mockDll.Verify(dll => dll.GetDataCount(), Times.Once);
        }
        finally
        {
            Marshal.FreeHGlobal(pointer);
        }
    }


    [Fact]
    public async Task GetAllCars_WhenCountRetrievalThrows_PropagatesException()
    {
        var pointer = Marshal.AllocHGlobal(1);
        try
        {
            var nativeException = new EntryPointNotFoundException("GetDataCount");
            _mockDll.Setup(dll => dll.GetDataFromDb()).Returns(pointer);
            _mockDll.Setup(dll => dll.GetDataCount()).Throws(nativeException);


            var exception = await Assert.ThrowsAsync<EntryPointNotFoundException>(
                () => _sut.GetAllCars());


            Assert.Same(nativeException, exception);
            _mockDll.Verify(dll => dll.GetDataFromDb(), Times.Once);
            _mockDll.Verify(dll => dll.GetDataCount(), Times.Once);
        }
        finally
        {
            Marshal.FreeHGlobal(pointer);
        }
    }


    [Fact]
    public async Task GetAllUsers_WhenDataPointerIsNull_ThrowsBeforeReadingRecords()
    {
        _mockDll.Setup(dll => dll.GetUsers()).Returns(IntPtr.Zero);


        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.GetAllUsers());


        Assert.Equal("GetUsers returned a null pointer.", exception.Message);
        _mockDll.Verify(dll => dll.GetUsers(), Times.Once);
        _mockDll.VerifyNoOtherCalls();
    }


    [Fact]
    public async Task GetAllUsers_WhenDataRetrievalThrows_PropagatesException()
    {
        var nativeException = new DllNotFoundException("fakedll.dll");
        _mockDll.Setup(dll => dll.GetUsers()).Throws(nativeException);


        var exception = await Assert.ThrowsAsync<DllNotFoundException>(
            () => _sut.GetAllUsers());


        Assert.Same(nativeException, exception);
        _mockDll.Verify(dll => dll.GetUsers(), Times.Once);
        _mockDll.VerifyNoOtherCalls();
    }


    [Fact]
    public async Task GetAllUsers_WhenThreeRecordsExist_AdvancesPointerAndMapsEachRecord()
    {
        var firstUser = new NativeUser
        {
            UserId = 42,
            Username = "alice",
            Email = "alice@example.com"
        };
        var secondUser = new NativeUser
        {
            UserId = 73,
            Username = "bob",
            Email = "bob@example.com"
        };
        var thirdUser = new NativeUser
        {
            UserId = 105,
            Username = "charlie",
            Email = "charlie@example.com"
        };
        var pointer = AllocateUsers(firstUser, secondUser, thirdUser);
        try
        {
            _mockDll.Setup(dll => dll.GetUsers()).Returns(pointer);


            var users = await _sut.GetAllUsers();


            Assert.Collection(users,
                user =>
                {
                    Assert.Equal(firstUser.UserId, user.Id);
                    Assert.Equal(firstUser.Username, user.Username);
                    Assert.Equal(firstUser.Email, user.Email);
                },
                user =>
                {
                    Assert.Equal(secondUser.UserId, user.Id);
                    Assert.Equal(secondUser.Username, user.Username);
                    Assert.Equal(secondUser.Email, user.Email);
                },
                user =>
                {
                    Assert.Equal(thirdUser.UserId, user.Id);
                    Assert.Equal(thirdUser.Username, user.Username);
                    Assert.Equal(thirdUser.Email, user.Email);
                });
            _mockDll.Verify(dll => dll.GetUsers(), Times.Once);
            _mockDll.VerifyNoOtherCalls();
        }
        finally
        {
            Marshal.FreeHGlobal(pointer);
        }
    }


    [Fact]
    public async Task GetAllUsers_WhenCalledRepeatedly_QueriesNativeDataOnEveryCall()
    {
        var expectedUsers = Enumerable.Range(1, 3)
            .Select(id => new NativeUser
            {
                UserId = id,
                Username = $"user{id}",
                Email = $"user{id}@example.com"
            })
            .ToArray();
        var pointer = AllocateUsers(expectedUsers);
        try
        {
            _mockDll.Setup(dll => dll.GetUsers()).Returns(pointer);


            await _sut.GetAllUsers();
            await _sut.GetAllUsers();


            _mockDll.Verify(dll => dll.GetUsers(), Times.Exactly(2));
            _mockDll.VerifyNoOtherCalls();
        }
        finally
        {
            Marshal.FreeHGlobal(pointer);
        }
    }


    [Theory]
    [InlineData(null, "password")]
    [InlineData("", "password")]
    [InlineData("   ", "password")]
    [InlineData("user", null)]
    [InlineData("user", "")]
    [InlineData("us\0er", "password")]
    [InlineData("user", "pass\0word")]
    public void Login_WhenArgumentsAreInvalid_DoesNotCallNativeLogin(
        string? username, string? password)
    {
        Assert.ThrowsAny<ArgumentException>(
            () => _sut.Login(username!, password!, out _, out _));


        _mockDll.Verify(dll => dll.Login(
            It.IsAny<string>(),
            It.IsAny<string>(),
            out It.Ref<int>.IsAny,
            out It.Ref<IntPtr>.IsAny), Times.Never);
        _mockDll.VerifyNoOtherCalls();
    }


    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Login_WithValidArguments_ForwardsUnchangedCredentialsExactlyOnce(bool authenticated)
    {
        const string username = " alice ";
        const string password = " password ";
        var nativeUserId = authenticated ? 42 : 0;
        var emailPointer = IntPtr.Zero;
        _mockDll.Setup(dll => dll.Login(username, password, out nativeUserId, out emailPointer))
            .Returns(authenticated);


        var result = _sut.Login(username, password, out _, out _);


        Assert.Equal(authenticated, result);
        _mockDll.Verify(
            dll => dll.Login(username, password, out nativeUserId, out emailPointer),
            Times.Once);
        _mockDll.VerifyNoOtherCalls();
    }


    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Login_WhenCalledRepeatedly_CallsNativeLoginEveryTime(bool authenticated)
    {
        var nativeUserId = authenticated ? 42 : 0;
        var emailPointer = IntPtr.Zero;
        _mockDll.Setup(dll => dll.Login("alice", "password", out nativeUserId, out emailPointer))
            .Returns(authenticated);


        _sut.Login("alice", "password", out _, out _);
        _sut.Login("alice", "password", out _, out _);


        _mockDll.Verify(
            dll => dll.Login("alice", "password", out nativeUserId, out emailPointer),
            Times.Exactly(2));
        _mockDll.VerifyNoOtherCalls();
    }


    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Login_WhenNativeCallThrows_PropagatesSameException(bool entryPointMissing)
    {
        Exception nativeException = entryPointMissing
            ? new EntryPointNotFoundException("Login")
            : new DllNotFoundException("fakedll.dll");
        var nativeUserId = 0;
        var emailPointer = IntPtr.Zero;
        _mockDll.Setup(dll => dll.Login("alice", "password", out nativeUserId, out emailPointer))
            .Throws(nativeException);


        var exception = Assert.Throws(nativeException.GetType(),
            () => _sut.Login("alice", "password", out _, out _));


        Assert.Same(nativeException, exception);
        _mockDll.Verify(
            dll => dll.Login("alice", "password", out nativeUserId, out emailPointer),
            Times.Once);
        _mockDll.VerifyNoOtherCalls();
    }


    private static IntPtr AllocateUsers(params NativeUser[] users)
    {
        var itemSize = Marshal.SizeOf<NativeUser>();
        var pointer = Marshal.AllocHGlobal(itemSize * users.Length);
        try
        {
            for (var index = 0; index < users.Length; index++)
            {
                Marshal.StructureToPtr(
                    users[index], IntPtr.Add(pointer, index * itemSize), false);
            }


            return pointer;
        }
        catch
        {
            Marshal.FreeHGlobal(pointer);
            throw;
        }
    }


}





