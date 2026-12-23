namespace BachelorProduct.Contracts.Models;

public class Wishlist
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public UserModel User { get; set; } = null!;
    public int CarId { get; set; }
    public CarModel Car { get; set; } = null!;
}
