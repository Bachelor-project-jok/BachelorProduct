namespace BachelorProduct.Contracts.Models;


public class CarModel
{
    public int Id { get; set; }
    public string Manufacturer { get; set; } = "";
    public string Name { get; set; } = "";
    public int Price { get; set; }
    public int Year { get; set; }


    public void CheckCar()
    {
        if (string.IsNullOrWhiteSpace(Manufacturer))
        {
            throw new ArgumentException("Manufacturer cannot be empty.");
        }


        if (Manufacturer.Length < 2 || Manufacturer.Length > 50)
        {
            throw new ArgumentException("Manufacturer must be between 2 and 50 characters.");
        }


        if (!Manufacturer.Any(char.IsLetter))
        {
            throw new ArgumentException("Manufacturer must contain at least one letter.");
        }


        if (string.IsNullOrWhiteSpace(Name))
        {
            throw new ArgumentException("Name cannot be empty.");
        }


        if (Name.Length > 50)
        {
            throw new ArgumentException("Name cannot be longer than 50 characters.");
        }


        if (!Name.Any(char.IsLetterOrDigit))
        {
            throw new ArgumentException("Name must contain at least one letter or number.");
        }


        if (Price < 1_000 || Price > 1_000_000)
        {
            throw new ArgumentException("Price must be between 1,000 and 1,000,000.");
        }


        if (Year < 1900 || Year > DateTime.UtcNow.Year + 1)
        {
            throw new ArgumentException("Year must be between 1900 and next year.");
        }
    }
}



