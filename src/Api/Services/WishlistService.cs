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
        var cars = await _wishlistRepository.GetCarsFromWishlistAsync(userId, pagination.Page, pagination.PageSize, cancellationToken);
        var totalCount = await _wishlistRepository.CountCarsInWishlistAsync(userId, cancellationToken);

        var response = new PagedResponse<CarResponse>
        {
            Results = cars.Select(CarLinks.ToWishlistResponse).ToList(),
            Page = pagination.Page,
            PageSize = pagination.PageSize,
            TotalCount = totalCount
        };
        response.Links = PaginationLinks.Create(path, response.Page, response.PageSize, response.TotalPages);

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
