using BachelorProduct.Api.Services;
using BachelorProduct.Api.Services.Helpers;
using BachelorProduct.Contracts.Dtos;
using BachelorProduct.Contracts.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BachelorProduct.Api.Controllers.v1;

[ApiController]
[Authorize]
[Route("api/v1/cars")]
public class CarsController : ControllerBase
{
    private readonly CarService _carService;

    public CarsController(CarService carService)
    {
        _carService = carService;
    }

    // Returns one page of cars from the SQLite database.
    // WorkerHost copies them there from the DLL when the API starts.
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType(typeof(PagedResponse<CarResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetCarsPage([FromQuery] PaginationQuery pagination, CancellationToken cancellationToken)
    {
        var carsPage = await _carService.GetCarsPageAsync(pagination, cancellationToken);
        var isAdmin = User.IsInRole("admin");

        return Ok(new PagedResponse<CarResponse>
        {
            Results = carsPage.Results.Select(car => CarLinks.ToResponse(car, isAdmin)).ToList(),
            Page = carsPage.Page,
            PageSize = carsPage.PageSize,
            TotalCount = carsPage.TotalCount,
            Links = PaginationLinks.Create(Request.Path, carsPage.Page, carsPage.PageSize, carsPage.TotalPages)
        });
    }

    [HttpGet("{id:int}")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType(typeof(CarResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCarById(int id, CancellationToken cancellationToken)
    {
        var car = await _carService.GetCarByIdAsync(id, cancellationToken);
        if (car is null)
        {
            return NotFound();
        }

        return Ok(CarLinks.ToResponse(car, User.IsInRole("admin")));
    }

    [HttpPost]
    [Authorize(Roles = "admin")]
    [ProducesResponseType(typeof(CarModel), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreateCar([FromBody] CarModel car, CancellationToken cancellationToken)
    {
        try
        {
            var newCar = await _carService.CreateCarAsync(car, cancellationToken);
            return CreatedAtAction(nameof(GetCarById), new { id = newCar.Id }, newCar);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateCar(int id, [FromBody] CarModel car, CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _carService.UpdateCarAsync(id, car, cancellationToken);
            return updated ? NoContent() : NotFound();
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteCar(int id, CancellationToken cancellationToken)
    {
        var deleted = await _carService.DeleteCarAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }
}
