namespace BachelorProduct.Contracts.Models;

public class Wishlist
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public int CarId { get; set; }
    public Car Car { get; set; } = null!;
}
