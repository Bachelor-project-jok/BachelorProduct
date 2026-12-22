using BachelorProduct.Api.Data;
using BachelorProduct.Contracts.Dtos;
using BachelorProduct.Contracts.Models;
using Microsoft.EntityFrameworkCore;

namespace BachelorProduct.Api.Repositories;

public class WishlistRepository
{
    private readonly AppDbContext _db;

    public WishlistRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResponse<CarModel>> GetCarsFromWishlistAsync(int userId, int page, int pageSize, CancellationToken cancellationToken)
    {
        var userWishlist = _db.Wishlists
            .AsNoTracking()
            .Where(wishlist => wishlist.UserId == userId);

        var totalCount = await userWishlist.CountAsync(cancellationToken);
        var cars = await userWishlist
            .OrderBy(wishlist => wishlist.CarId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(wishlist => wishlist.Car)
            .ToListAsync(cancellationToken);

        return new PagedResponse<CarModel> { Results = cars, Page = page, PageSize = pageSize, TotalCount = totalCount };
    }

    public async Task<bool> AddCarToWishlistAsync(int userId, int carId, CancellationToken cancellationToken)
    {
        var carExists = await _db.Cars.AnyAsync(car => car.Id == carId, cancellationToken);
        if (!carExists)
        {
            return false;
        }

        var alreadyAdded = await _db.Wishlists.AnyAsync(
            wishlist => wishlist.UserId == userId && wishlist.CarId == carId,
            cancellationToken);
        if (!alreadyAdded)
        {
            _db.Wishlists.Add(new Wishlist { UserId = userId, CarId = carId });
            await _db.SaveChangesAsync(cancellationToken);
        }

        return true;
    }

    public async Task<bool> RemoveCarFromWishlistAsync(int userId, int carId, CancellationToken cancellationToken)
    {
        var savedWishlist = await _db.Wishlists.FirstOrDefaultAsync(
            wishlist => wishlist.UserId == userId && wishlist.CarId == carId,
            cancellationToken);
        if (savedWishlist is null)
        {
            return false;
        }

        _db.Wishlists.Remove(savedWishlist);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
