namespace BachelorProduct.Contracts.Dtos;

public class CarResponse
{
    public int Id { get; set; }
    public string Manufacturer { get; set; } = "";
    public string Name { get; set; } = "";
    public int Price { get; set; }
    public int Year { get; set; }
    public List<HateoasLink> Links { get; set; } = [];
}
