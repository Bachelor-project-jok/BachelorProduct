using BachelorProduct.Contracts.Models;


namespace Tests.Api.Models;


public class CarModelTests
{


    private const string word49 = "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA";
    private const string word50 = "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA";
    private const string word51 = "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA";
    private const string word52 = "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA";


    // -------------------------------------------------------------------------
    //  Happy Paths
    // -------------------------------------------------------------------------


    [Theory]
    [InlineData("Toyota", "A4", 200000, 2023)] // Valid partition (middle)
    [InlineData("Ford-2", "A4", 200000, 2023)] // Valid partition (letters + digits/symbols)
    [InlineData("VW", "A4", 200000, 2023)]     // Valid lower boundary (length 2)
    [InlineData("ABC", "A4", 200000, 2023)]    // Valid lower boundary + 1 (length 3)
    [InlineData(word49, "A4", 200000, 2023)]   // Valid upper boundary - 1 (length 49)
    [InlineData(word50, "A4", 200000, 2023)]   // Valid upper boundary (length 50)
    public void CheckCar_ValidManufacturer_DoesNotThrow(
        string manufacturer, string name, int price, int year)
    {
        var car = new CarModel { Manufacturer = manufacturer, Name = name, Price = price, Year = year };


        var exception = Record.Exception(() => car.CheckCar());


        Assert.Null(exception);
    }


    [Theory]
    [InlineData("Audi", "Corolla", 200000, 2023)] // Valid partition (letters)
    [InlineData("Audi", "911", 200000, 2023)]     // Valid partition (digits only)
    [InlineData("Audi", "Model S", 200000, 2023)] // Valid partition (with space)
    [InlineData("Audi", "a", 200000, 2023)]       // Valid lower boundary (length 1)
    [InlineData("Audi", "ab", 200000, 2023)]      // Valid lower boundary + 1 (length 2)
    [InlineData("Audi", word49, 200000, 2023)]    // Valid upper boundary - 1 (length 49)
    [InlineData("Audi", word50, 200000, 2023)]    // Valid upper boundary (length 50)
    public void CheckCar_ValidName_DoesNotThrow(
        string manufacturer, string name, int price, int year)
    {
        var car = new CarModel { Manufacturer = manufacturer, Name = name, Price = price, Year = year };


        var exception = Record.Exception(() => car.CheckCar());


        Assert.Null(exception);
    }


    [Theory]
    [InlineData("Audi", "A4", 25000, 2023)]   // Valid partition (middle)
    [InlineData("Audi", "A4", 1000, 2023)]    // Valid lower boundary
    [InlineData("Audi", "A4", 1001, 2023)]    // Valid lower boundary + 1
    [InlineData("Audi", "A4", 999999, 2023)]  // Valid upper boundary - 1
    [InlineData("Audi", "A4", 1000000, 2023)] // Valid upper boundary
    public void CheckCar_ValidPrice_DoesNotThrow(
        string manufacturer, string name, int price, int year)
    {
        var car = new CarModel { Manufacturer = manufacturer, Name = name, Price = price, Year = year };


        var exception = Record.Exception(() => car.CheckCar());


        Assert.Null(exception);
    }


    [Theory]
    [InlineData("Audi", "A4", 200000, 2020)] // Valid partition (middle)
    [InlineData("Audi", "A4", 200000, 1900)] // Valid lower boundary
    [InlineData("Audi", "A4", 200000, 1901)] // Valid lower boundary + 1
    public void CheckCar_ValidYear_DoesNotThrow(
        string manufacturer, string name, int price, int year)
    {
        var car = new CarModel { Manufacturer = manufacturer, Name = name, Price = price, Year = year };


        var exception = Record.Exception(() => car.CheckCar());


        Assert.Null(exception);
    }


    [Theory]
    [InlineData(0)] // Valid upper boundary - 1 (current year)
    [InlineData(1)] // Valid upper boundary (next year)
    public void CheckCar_ValidYearBoundary_DoesNotThrow(int yearOffset)
    {
        var car = new CarModel { Manufacturer = "Audi", Name = "A4", Price = 200000, Year = DateTime.UtcNow.Year + yearOffset };


        var exception = Record.Exception(() => car.CheckCar());


        Assert.Null(exception);
    }


    // -------------------------------------------------------------------------
    //  Unhappy Paths
    // -------------------------------------------------------------------------


    [Theory]
    [InlineData(null, "A4", 200000, 2023, "Manufacturer cannot be empty.")]
    [InlineData("", "A4", 200000, 2023, "Manufacturer cannot be empty.")]
    [InlineData(" ", "A4", 200000, 2023, "Manufacturer cannot be empty.")]
    [InlineData("A", "A4", 200000, 2023, "Manufacturer must be between 2 and 50 characters.")]
    [InlineData(word51, "A4", 200000, 2023, "Manufacturer must be between 2 and 50 characters.")]
    [InlineData(word52, "A4", 200000, 2023, "Manufacturer must be between 2 and 50 characters.")]
    [InlineData("12", "A4", 200000, 2023, "Manufacturer must contain at least one letter.")]
    [InlineData("---", "A4", 200000, 2023, "Manufacturer must contain at least one letter.")]
    public void CheckCar_InvalidManufacturer_ThrowsOriginalMessage(
        string? manufacturer, string name, int price, int year, string expectedMessage)
    {
        var car = new CarModel { Manufacturer = manufacturer!, Name = name, Price = price, Year = year };


        var exception = Assert.Throws<ArgumentException>(() => car.CheckCar());


        Assert.Equal(expectedMessage, exception.Message);
    }


    [Theory]
    [InlineData("Audi", null, 200000, 2023, "Name cannot be empty.")]
    [InlineData("Audi", "", 200000, 2023, "Name cannot be empty.")]
    [InlineData("Audi", " ", 200000, 2023, "Name cannot be empty.")]
    [InlineData("Audi", word51, 200000, 2023, "Name cannot be longer than 50 characters.")]
    [InlineData("Audi", word52, 200000, 2023, "Name cannot be longer than 50 characters.")]
    [InlineData("Audi", "---", 200000, 2023, "Name must contain at least one letter or number.")]
    [InlineData("Audi", "!@#$%", 200000, 2023, "Name must contain at least one letter or number.")]
    public void CheckCar_InvalidName_ThrowsOriginalMessage(
        string manufacturer, string? name, int price, int year, string expectedMessage)
    {
        var car = new CarModel { Manufacturer = manufacturer, Name = name!, Price = price, Year = year };


        var exception = Assert.Throws<ArgumentException>(() => car.CheckCar());


        Assert.Equal(expectedMessage, exception.Message);
    }


    [Theory]
    [InlineData("Audi", "A4", -500, 2023, "Price must be between 1,000 and 1,000,000.")]
    [InlineData("Audi", "A4", 0, 2023, "Price must be between 1,000 and 1,000,000.")]
    [InlineData("Audi", "A4", 500, 2023, "Price must be between 1,000 and 1,000,000.")]
    [InlineData("Audi", "A4", 998, 2023, "Price must be between 1,000 and 1,000,000.")]
    [InlineData("Audi", "A4", 999, 2023, "Price must be between 1,000 and 1,000,000.")]
    [InlineData("Audi", "A4", 1000001, 2023, "Price must be between 1,000 and 1,000,000.")]
    [InlineData("Audi", "A4", 1000002, 2023, "Price must be between 1,000 and 1,000,000.")]
    [InlineData("Audi", "A4", 5000000, 2023, "Price must be between 1,000 and 1,000,000.")]
    public void CheckCar_InvalidPrice_ThrowsOriginalMessage(
        string manufacturer, string name, int price, int year, string expectedMessage)
    {
        var car = new CarModel { Manufacturer = manufacturer, Name = name, Price = price, Year = year };


        var exception = Assert.Throws<ArgumentException>(() => car.CheckCar());


        Assert.Equal(expectedMessage, exception.Message);
    }


    [Theory]
    [InlineData("Audi", "A4", 200000, -100, "Year must be between 1900 and next year.")]
    [InlineData("Audi", "A4", 200000, 0, "Year must be between 1900 and next year.")]
    [InlineData("Audi", "A4", 200000, 1500, "Year must be between 1900 and next year.")]
    [InlineData("Audi", "A4", 200000, 1898, "Year must be between 1900 and next year.")]
    [InlineData("Audi", "A4", 200000, 1899, "Year must be between 1900 and next year.")]
    public void CheckCar_InvalidYear_ThrowsOriginalMessage(
        string manufacturer, string name, int price, int year, string expectedMessage)
    {
        var car = new CarModel { Manufacturer = manufacturer, Name = name, Price = price, Year = year };


        var exception = Assert.Throws<ArgumentException>(() => car.CheckCar());


        Assert.Equal(expectedMessage, exception.Message);
    }


    [Theory]
    [InlineData(2)] // Invalid upper boundary
    [InlineData(3)] // Invalid upper boundary + 1
    [InlineData(24)] // Invalid partition (far future)
    public void CheckCar_InvalidYearBoundary_ThrowsOriginalMessage(int yearOffset)
    {
        var car = new CarModel { Manufacturer = "Audi", Name = "A4", Price = 200000, Year = DateTime.UtcNow.Year + yearOffset };


        var exception = Assert.Throws<ArgumentException>(() => car.CheckCar());


        Assert.Equal("Year must be between 1900 and next year.", exception.Message);
    }
}



