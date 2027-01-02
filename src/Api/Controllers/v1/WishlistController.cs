using System.Security.Claims;
using BachelorProduct.Api.Services;
using BachelorProduct.Contracts.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BachelorProduct.Api.Controllers.v1;

[ApiController]
[Authorize]
[Route("api/v1/wishlists/cars")]
public class WishlistController : ControllerBase
{
    private readonly WishlistService _wishlistService;

    public WishlistController(WishlistService wishlistService)
    {
        _wishlistService = wishlistService;
    }

    [HttpGet(Name = nameof(GetCarsFromWishlist))]
    [ProducesResponseType(typeof(PagedResponse<CarResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ResponseCache(
        Duration = 1800,
        Location = ResponseCacheLocation.Client,
        VaryByHeader = "Authorization")]
    public async Task<IActionResult> GetCarsFromWishlist([FromQuery] PaginationQuery pagination, CancellationToken cancellationToken)
    {
        var carsPage = await _wishlistService.GetCarsFromWishlistAsync(GetUserId(), pagination, Request.Path, cancellationToken);
        return Ok(carsPage);
    }

    [HttpPost("{carId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> AddCarToWishlist(int carId, CancellationToken cancellationToken)
    {
        var added = await _wishlistService.AddCarToWishlistAsync(GetUserId(), carId, cancellationToken);
        return added
            ? Ok(new SimpleResponse
            {
                Id = carId,
                Links =
                [
                    new()
                    {
                        Rel = "wishlists/cars",
                        Href = Url.Link(nameof(GetCarsFromWishlist), null)
                            ?? throw new InvalidOperationException("Could not generate the wishlist collection link."),
                        Method = "GET"
                    }
                ]
            })
            : NotFound();
    }

    [HttpDelete("{carId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> RemoveCarFromWishlist(int carId, CancellationToken cancellationToken)
    {
        var removed = await _wishlistService.RemoveCarFromWishlistAsync(GetUserId(), carId, cancellationToken);
        return removed
            ? Ok(new SimpleResponse
            {
                Id = carId,
                Links =
                [
                    new()
                    {
                        Rel = "wishlists/cars",
                        Href = Url.Link(nameof(GetCarsFromWishlist), null)
                            ?? throw new InvalidOperationException("Could not generate the wishlist collection link."),
                        Method = "GET"
                    }
                ]
            })
            : NotFound();
    }

    private int GetUserId() => int.Parse(User.FindFirstValue("sub")!);
}
