namespace BachelorProduct.Contracts.Dtos;

public class CarRequest
{
    public string Manufacturer { get; set; } = "";
    public string Name { get; set; } = "";
    public int Price { get; set; }
    public int Year { get; set; }
}
