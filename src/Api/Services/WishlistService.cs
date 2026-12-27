using BachelorProduct.Api.Repositories;
using BachelorProduct.Api.Services.Helpers;
using BachelorProduct.Contracts.Dtos;

namespace BachelorProduct.Api.Services;

public class WishlistService
{
    private readonly WishlistRepository _wishlistRepository;

    public WishlistService(WishlistRepository wishlistRepository)
    {
        _wishlistRepository = wishlistRepository;
    }

    public async Task<PagedResponse<CarResponse>> GetCarsFromWishlistAsync(int userId, PaginationQuery pagination, string path, CancellationToken cancellationToken)
    {
        var cars = await _wishlistRepository.GetCarsFromWishlistAsync(userId, pagination.Limit, pagination.Offset, cancellationToken);
        var totalCount = await _wishlistRepository.CountCarsInWishlistAsync(userId, cancellationToken);

        var response = new PagedResponse<CarResponse>
        {
            Results = cars.Select(CarLinks.ToWishlistResponse).ToList(),
            Limit = pagination.Limit,
            Offset = pagination.Offset,
            TotalCount = totalCount
        };
        response.Links = PaginationLinks.Create(path, response.Limit, response.Offset, response.TotalCount);

        return response;
    }

    public async Task<bool> AddCarToWishlistAsync(int userId, int carId, CancellationToken cancellationToken)
    {
        return await _wishlistRepository.AddCarToWishlistAsync(userId, carId, cancellationToken);
    }

    public async Task<bool> RemoveCarFromWishlistAsync(int userId, int carId, CancellationToken cancellationToken)
    {
        return await _wishlistRepository.RemoveCarFromWishlistAsync(userId, carId, cancellationToken);
    }
}
