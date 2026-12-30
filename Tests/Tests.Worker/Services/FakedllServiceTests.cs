using BachelorProduct.Worker.Natives;
using BachelorProduct.Worker.Services;
using Moq;
using System.Runtime.InteropServices;


namespace Tests.Worker.Services;


public sealed class FakedllServiceTests
{
    private readonly Mock<IFakedllNative> _mockDll;
    private readonly FakedllService _sut;


    public FakedllServiceTests()
    {
        _mockDll = new Mock<IFakedllNative>(MockBehavior.Strict);
        _sut = new FakedllService(_mockDll.Object);
    }


    // Black-box tests
    [Fact]
    public async Task GetAllCars_WhenDllReportsZeroCars_ReturnsEmptyList()
    {
        var pointer = Marshal.AllocHGlobal(1);
        try
        {
            _mockDll.Setup(dll => dll.GetDataFromDb()).Returns(pointer);
            _mockDll.Setup(dll => dll.GetDataCount()).Returns(0);


            Assert.Empty(await _sut.GetAllCars());
        }
        finally
        {
            Marshal.FreeHGlobal(pointer);
        }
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
            () => _sut.Login(username!, password!, out _, out _, out _));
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
            () => _sut.Login(username, password, out _, out _, out _));
    }


    [Theory]
    [InlineData("password")]
    [InlineData(" password ")]
    [InlineData("   ")]
    public void Login_WithValidArguments_PreservesWhitespace(string password)
    {
        var nativeUserId = 42;
        var emailPointer = IntPtr.Zero;
        var rolePointer = IntPtr.Zero;
        _mockDll.Setup(dll => dll.Login(" user ", password, out nativeUserId, out emailPointer, out rolePointer))
            .Returns(true);


        var authenticated = _sut.Login(" user ", password, out var userId, out var email, out var role);


        Assert.True(authenticated);
        Assert.Equal(42, userId);
        Assert.Equal(string.Empty, email);
        Assert.Equal(string.Empty, role);
    }


    [Fact]
    public void Login_WhenAuthenticationSucceeds_ReturnsUserIdAndDecodedEmail()
    {
        var nativeUserId = 42;
        var emailPointer = Marshal.StringToHGlobalAnsi("alice@example.com");
        var rolePointer = Marshal.StringToHGlobalAnsi("admin");
        try
        {
            _mockDll.Setup(dll => dll.Login("alice", "password", out nativeUserId, out emailPointer, out rolePointer))
                .Returns(true);


            var authenticated = _sut.Login("alice", "password", out var userId, out var email, out var role);


            Assert.True(authenticated);
            Assert.Equal(42, userId);
            Assert.Equal("alice@example.com", email);
            Assert.Equal("admin", role);
        }
        finally
        {
            Marshal.FreeHGlobal(emailPointer);
            Marshal.FreeHGlobal(rolePointer);
        }
    }


    [Fact]
    public void Login_WhenAuthenticationFails_ReturnsFalseWithZeroUserIdAndEmptyEmail()
    {
        var nativeUserId = 0;
        var emailPointer = IntPtr.Zero;
        var rolePointer = IntPtr.Zero;
        _mockDll.Setup(dll => dll.Login("alice", "wrong-password", out nativeUserId, out emailPointer, out rolePointer))
            .Returns(false);


        var authenticated = _sut.Login("alice", "wrong-password", out var userId, out var email, out var role);


        Assert.False(authenticated);
        Assert.Equal(0, userId);
        Assert.Equal(string.Empty, email);
        Assert.Equal(string.Empty, role);
    }


    // White-box tests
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
            () => _sut.Login(username!, password!, out _, out _, out _));


        _mockDll.Verify(dll => dll.Login(
            It.IsAny<string>(),
            It.IsAny<string>(),
            out It.Ref<int>.IsAny,
            out It.Ref<IntPtr>.IsAny,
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
        var rolePointer = IntPtr.Zero;
        _mockDll.Setup(dll => dll.Login(username, password, out nativeUserId, out emailPointer, out rolePointer))
            .Returns(authenticated);


        var result = _sut.Login(username, password, out _, out _, out _);


        Assert.Equal(authenticated, result);
        _mockDll.Verify(
            dll => dll.Login(username, password, out nativeUserId, out emailPointer, out rolePointer),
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
        var rolePointer = IntPtr.Zero;
        _mockDll.Setup(dll => dll.Login("alice", "password", out nativeUserId, out emailPointer, out rolePointer))
            .Returns(authenticated);


        _sut.Login("alice", "password", out _, out _, out _);
        _sut.Login("alice", "password", out _, out _, out _);


        _mockDll.Verify(
            dll => dll.Login("alice", "password", out nativeUserId, out emailPointer, out rolePointer),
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
        var rolePointer = IntPtr.Zero;
        _mockDll.Setup(dll => dll.Login("alice", "password", out nativeUserId, out emailPointer, out rolePointer))
            .Throws(nativeException);


        var exception = Assert.Throws(nativeException.GetType(),
            () => _sut.Login("alice", "password", out _, out _, out _));


        Assert.Same(nativeException, exception);
        _mockDll.Verify(
            dll => dll.Login("alice", "password", out nativeUserId, out emailPointer, out rolePointer),
            Times.Once);
        _mockDll.VerifyNoOtherCalls();
    }


}
