using System.Security.Claims;
using BachelorProduct.Api.Repositories;
using BachelorProduct.Api.Services;
using BachelorProduct.Contracts.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BachelorProduct.Api.Controllers.v1;

[ApiController]
[Authorize]
[Route("api/v1/wishlist")]
public class WishlistController : ControllerBase
{
    private readonly WishlistRepository _wishlistRepository;

    public WishlistController(WishlistRepository wishlistRepository)
    {
        _wishlistRepository = wishlistRepository;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<CarModel>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ResponseCache(
        Duration = 1800,
        Location = ResponseCacheLocation.Client,
        VaryByHeader = "Authorization")]
    public async Task<IActionResult> GetCarsFromWishlist([FromQuery] PaginationQuery pagination, CancellationToken cancellationToken)
    {
        var carsPage = await _wishlistRepository.GetCarsFromWishlistAsync(
            GetUserId(), pagination.Page, pagination.PageSize, cancellationToken);
        carsPage.Links = PaginationLinks.Create(Request.Path, carsPage.Page, carsPage.PageSize, carsPage.TotalPages);
        return Ok(carsPage);
    }

    [HttpPost("{carId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> AddCarToWishlist(int carId, CancellationToken cancellationToken)
    {
        var added = await _wishlistRepository.AddCarToWishlistAsync(GetUserId(), carId, cancellationToken);
        return added ? NoContent() : NotFound();
    }

    [HttpDelete("{carId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> RemoveCarFromWishlist(int carId, CancellationToken cancellationToken)
    {
        var removed = await _wishlistRepository.RemoveCarFromWishlistAsync(GetUserId(), carId, cancellationToken);
        return removed ? NoContent() : NotFound();
    }

    private int GetUserId() => int.Parse(User.FindFirstValue("sub")!);
}
