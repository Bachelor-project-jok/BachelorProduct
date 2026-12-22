using BachelorProduct.Worker.Natives;
using BachelorProduct.Worker.Services;
using Moq;
using System.Runtime.InteropServices;
using static Tests.Worker.Services.Helpers;


namespace Tests.Worker.Services.Blackbox;


public sealed class FakedllServiceTests
{
    private readonly Mock<IFakedllNative> _mockDll;
    private readonly FakedllService _sut;


    public FakedllServiceTests()
    {
        _mockDll = new Mock<IFakedllNative>(MockBehavior.Strict);
        _sut = new FakedllService(_mockDll.Object);
    }


    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    public async Task GetAllCars_ReturnsTheNumberOfCarsReportedByTheDll(int count)
    {
        var expectedCars = Enumerable.Range(1, count)
            .Select(id => new NativeCar
            {
                Id = id,
                Manufacturer = $"Manufacturer {id}",
                Name = $"Car {id}",
                Price = id * 1000,
                Year = 2020 + id
            })
            .ToArray();


        using var nativeData = NativeData<NativeCar>.Create(expectedCars);
        _mockDll.Setup(dll => dll.GetDataFromDb()).Returns(nativeData.Pointer);
        _mockDll.Setup(dll => dll.GetDataCount()).Returns(expectedCars.Length);


        var cars = await _sut.GetAllCars();


        Assert.Equal(expectedCars.Length, cars.Count);
        for (var index = 0; index < expectedCars.Length; index++)
        {
            Assert.Equal(expectedCars[index].Id, cars[index].Id);
            Assert.Equal(expectedCars[index].Manufacturer, cars[index].Manufacturer);
            Assert.Equal(expectedCars[index].Name, cars[index].Name);
            Assert.Equal(expectedCars[index].Price, cars[index].Price);
            Assert.Equal(expectedCars[index].Year, cars[index].Year);
        }
    }


    [Fact]
    public async Task GetAllCars_WhenStringsAreEmptyOrMaxLengthAndNumbersAreZero_PreservesValues()
    {
        var maxLengthManufacturer = new string('A', 31);
        var maxLengthName = new string('B', 31);
        var expectedCars = new[]
        {
            new NativeCar
            {
                Id = 1,
                Manufacturer = "",
                Name = "",
                Price = 0,
                Year = 0
            },
            new NativeCar
            {
                Id = 2,
                Manufacturer = maxLengthManufacturer,
                Name = maxLengthName,
                Price = 10000,
                Year = 2026
            }
        };
        using var nativeData = NativeData<NativeCar>.Create(expectedCars);
        _mockDll.Setup(dll => dll.GetDataFromDb()).Returns(nativeData.Pointer);
        _mockDll.Setup(dll => dll.GetDataCount()).Returns(expectedCars.Length);


        var cars = await _sut.GetAllCars();


        Assert.Equal(2, cars.Count);
        Assert.Equal(1, cars[0].Id);
        Assert.Equal("", cars[0].Manufacturer);
        Assert.Equal("", cars[0].Name);
        Assert.Equal(0, cars[0].Price);
        Assert.Equal(0, cars[0].Year);
        Assert.Equal(2, cars[1].Id);
        Assert.Equal(maxLengthManufacturer, cars[1].Manufacturer);
        Assert.Equal(maxLengthName, cars[1].Name);
        Assert.Equal(10000, cars[1].Price);
        Assert.Equal(2026, cars[1].Year);
    }


    [Fact]
    public async Task GetAllCars_WhenCalledRepeatedly_ReturnsTheSameCarData()
    {
        var expectedCars = new[]
        {
            new NativeCar
            {
                Id = 1,
                Manufacturer = "Motorola",
                Name = "Radio",
                Price = 100,
                Year = 2024
            }
        };
        using var nativeData = NativeData<NativeCar>.Create(expectedCars);
        _mockDll.Setup(dll => dll.GetDataFromDb()).Returns(nativeData.Pointer);
        _mockDll.Setup(dll => dll.GetDataCount()).Returns(expectedCars.Length);


        var firstResult = await _sut.GetAllCars();
        var secondResult = await _sut.GetAllCars();


        Assert.Equal(firstResult.Count, secondResult.Count);
        Assert.Equal(firstResult[0].Id, secondResult[0].Id);
        Assert.Equal(firstResult[0].Manufacturer, secondResult[0].Manufacturer);
        Assert.Equal(firstResult[0].Name, secondResult[0].Name);
        Assert.Equal(firstResult[0].Price, secondResult[0].Price);
        Assert.Equal(firstResult[0].Year, secondResult[0].Year);
        Assert.NotSame(firstResult, secondResult);
    }


    [Fact]
    public async Task GetAllCars_WhenDllReturnsNoData_ThrowsInvalidOperationException()
    {
        _mockDll.Setup(dll => dll.GetDataFromDb()).Returns(IntPtr.Zero);


        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.GetAllCars());


        Assert.Equal("GetDataFromDb returned  a null pointer.", exception.Message);
    }


    [Fact]
    public async Task GetAllCars_WhenDllIsNotLoaded_PropagatesDllNotFoundException()
    {
        _mockDll.Setup(dll => dll.GetDataFromDb())
            .Throws(new DllNotFoundException("fakedll.dll"));


        await Assert.ThrowsAsync<DllNotFoundException>(
            () => _sut.GetAllCars());
    }


    [Fact]
    public async Task GetAllUsers_ReturnsThreeMappedUsers()
    {
        var expectedUsers = Enumerable.Range(1, 3)
            .Select(id => new NativeUser
            {
                UserId = id,
                Username = $"user{id}",
                Email = $"user{id}@example.com"
            })
            .ToArray();
        using var nativeData = NativeData<NativeUser>.Create(expectedUsers);
        _mockDll.Setup(dll => dll.GetUsers()).Returns(nativeData.Pointer);


        var users = await _sut.GetAllUsers();


        Assert.Equal(expectedUsers.Length, users.Count);
        for (var index = 0; index < expectedUsers.Length; index++)
        {
            Assert.Equal(expectedUsers[index].UserId, users[index].Id);
            Assert.Equal(expectedUsers[index].Username, users[index].Username);
            Assert.Equal(expectedUsers[index].Email, users[index].Email);
        }
    }


    [Fact]
    public async Task GetAllUsers_WhenStringsAreEmptyOrMaxLengthAndIdIsZero_PreservesValues()
    {
        var maxLengthUsername = new string('A', 31);
        var maxLengthEmail = new string('B', 63);
        var expectedUsers = new[]
        {
            new NativeUser { UserId = 0, Username = "", Email = "" },
            new NativeUser
            {
                UserId = 2,
                Username = maxLengthUsername,
                Email = maxLengthEmail
            },
            new NativeUser { UserId = 3, Username = "user3", Email = "user3@example.com" }
        };
        using var nativeData = NativeData<NativeUser>.Create(expectedUsers);
        _mockDll.Setup(dll => dll.GetUsers()).Returns(nativeData.Pointer);


        var users = await _sut.GetAllUsers();


        Assert.Equal(3, users.Count);
        for (var index = 0; index < expectedUsers.Length; index++)
        {
            Assert.Equal(expectedUsers[index].UserId, users[index].Id);
            Assert.Equal(expectedUsers[index].Username, users[index].Username);
            Assert.Equal(expectedUsers[index].Email, users[index].Email);
        }
    }


    [Fact]
    public async Task GetAllUsers_WhenCalledRepeatedly_ReturnsTheSameUserData()
    {
        var expectedUsers = Enumerable.Range(1, 3)
            .Select(id => new NativeUser
            {
                UserId = id,
                Username = $"user{id}",
                Email = $"user{id}@example.com"
            })
            .ToArray();
        using var nativeData = NativeData<NativeUser>.Create(expectedUsers);
        _mockDll.Setup(dll => dll.GetUsers()).Returns(nativeData.Pointer);


        var firstResult = await _sut.GetAllUsers();
        var secondResult = await _sut.GetAllUsers();


        Assert.Equal(3, firstResult.Count);
        Assert.Equal(firstResult.Count, secondResult.Count);
        for (var index = 0; index < firstResult.Count; index++)
        {
            Assert.Equal(firstResult[index].Id, secondResult[index].Id);
            Assert.Equal(firstResult[index].Username, secondResult[index].Username);
            Assert.Equal(firstResult[index].Email, secondResult[index].Email);
        }
    }


    [Fact]
    public async Task GetAllUsers_WhenDllReturnsNoData_ThrowsInvalidOperationException()
    {
        _mockDll.Setup(dll => dll.GetUsers()).Returns(IntPtr.Zero);


        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.GetAllUsers());


        Assert.Equal("GetUsers returned a null pointer.", exception.Message);
    }


    [Fact]
    public async Task GetAllUsers_WhenDllIsNotLoaded_PropagatesDllNotFoundException()
    {
        _mockDll.Setup(dll => dll.GetUsers())
            .Throws(new DllNotFoundException("fakedll.dll"));


        await Assert.ThrowsAsync<DllNotFoundException>(
            () => _sut.GetAllUsers());
    }


    [Theory]
    [InlineData(null, "password", "username")]
    [InlineData("user", null, "password")]
    public void Login_WhenAnArgumentIsNull_ThrowsArgumentNullException(
        string? username, string? password, string parameterName)
    {
        Assert.Throws<ArgumentNullException>(parameterName,
            () => _sut.Login(username!, password!, out _, out _));
    }


    [Theory]
    [InlineData("", "password", "username")]
    [InlineData("   ", "password", "username")]
    [InlineData("\t\r\n", "password", "username")]
    [InlineData("\0user", "password", "username")]
    [InlineData("us\0er", "password", "username")]
    [InlineData("user\0", "password", "username")]
    [InlineData("user", "", "password")]
    [InlineData("user", "\0password", "password")]
    [InlineData("user", "pass\0word", "password")]
    [InlineData("user", "password\0", "password")]
    public void Login_WhenAnArgumentIsInvalid_ThrowsArgumentException(
        string username, string password, string parameterName)
    {
        Assert.Throws<ArgumentException>(parameterName,
            () => _sut.Login(username, password, out _, out _));
    }


    [Theory]
    [InlineData("password")]
    [InlineData(" password ")]
    [InlineData("   ")]
    public void Login_WithValidArguments_PreservesWhitespace(string password)
    {
        var nativeUserId = 42;
        var emailPointer = IntPtr.Zero;
        _mockDll.Setup(dll => dll.Login(" user ", password, out nativeUserId, out emailPointer))
            .Returns(true);


        var authenticated = _sut.Login(" user ", password, out var userId, out var email);


        Assert.True(authenticated);
        Assert.Equal(42, userId);
        Assert.Equal(string.Empty, email);
    }


    [Fact]
    public void Login_WhenAuthenticationSucceeds_ReturnsUserIdAndDecodedEmail()
    {
        var nativeUserId = 42;
        var emailPointer = Marshal.StringToHGlobalAnsi("alice@example.com");
        try
        {
            _mockDll.Setup(dll => dll.Login("alice", "password", out nativeUserId, out emailPointer))
                .Returns(true);


            var authenticated = _sut.Login("alice", "password", out var userId, out var email);


            Assert.True(authenticated);
            Assert.Equal(42, userId);
            Assert.Equal("alice@example.com", email);
        }
        finally
        {
            Marshal.FreeHGlobal(emailPointer);
        }
    }


    [Fact]
    public void Login_WhenAuthenticationFails_ReturnsFalseWithZeroUserIdAndEmptyEmail()
    {
        var nativeUserId = 0;
        var emailPointer = IntPtr.Zero;
        _mockDll.Setup(dll => dll.Login("alice", "wrong-password", out nativeUserId, out emailPointer))
            .Returns(false);


        var authenticated = _sut.Login("alice", "wrong-password", out var userId, out var email);


        Assert.False(authenticated);
        Assert.Equal(0, userId);
        Assert.Equal(string.Empty, email);
    }


    /// <summary>
    /// Writes native records into unmanaged memory and frees it when disposed.
    /// </summary>
    private sealed class NativeData<T> : IDisposable where T : struct
    {
        private NativeData(IntPtr pointer)
        {
            Pointer = pointer;
        }


        public IntPtr Pointer { get; }


        public static NativeData<T> Create(IReadOnlyList<T> records)
        {
            var itemSize = Marshal.SizeOf<T>();
            var pointer = Marshal.AllocHGlobal(itemSize * Math.Max(records.Count, 1));


            try
            {
                for (var index = 0; index < records.Count; index++)
                {
                    Marshal.StructureToPtr(
                        records[index],
                        IntPtr.Add(pointer, index * itemSize),
                        false);
                }


                return new NativeData<T>(pointer);
            }
            catch
            {
                Marshal.FreeHGlobal(pointer);
                throw;
            }
        }


        public void Dispose()
        {
            Marshal.FreeHGlobal(Pointer);
        }
    }


}



