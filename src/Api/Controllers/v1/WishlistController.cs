using System.Security.Claims;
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
    private readonly WishlistService _wishlistService;

    public WishlistController(WishlistService wishlistService)
    {
        _wishlistService = wishlistService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<Car>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetWishlist(CancellationToken cancellationToken)
    {
        var cars = await _wishlistService.GetCarsAsync(GetUserId(), cancellationToken);
        return Ok(cars);
    }

    [HttpPost("{carId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddCar(int carId, CancellationToken cancellationToken)
    {
        var added = await _wishlistService.AddCarAsync(GetUserId(), carId, cancellationToken);
        return added ? NoContent() : NotFound();
    }

    [HttpDelete("{carId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveCar(int carId, CancellationToken cancellationToken)
    {
        var removed = await _wishlistService.RemoveCarAsync(GetUserId(), carId, cancellationToken);
        return removed ? NoContent() : NotFound();
    }

    private int GetUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
