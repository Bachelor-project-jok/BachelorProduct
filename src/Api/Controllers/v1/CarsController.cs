using BachelorProduct.Api.Services;
using BachelorProduct.Contracts.Dtos;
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
    [HttpGet(Name = nameof(GetCarsPage))]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType(typeof(PagedResponse<CarResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetCarsPage([FromQuery] PaginationQuery pagination, CancellationToken cancellationToken)
    {
        var isAdmin = User.IsInRole("admin");
        var carsPage = await _carService.GetCarsPageAsync(pagination, Request.Path, isAdmin, cancellationToken);
        return Ok(carsPage);
    }

    [HttpGet("{id:int}")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType(typeof(CarResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCarById(int id, CancellationToken cancellationToken)
    {
        var isAdmin = User.IsInRole("admin");
        var car = await _carService.GetCarByIdAsync(id, isAdmin, cancellationToken);
        return car is null ? NotFound() : Ok(car);
    }

    [HttpPost]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [Authorize(Roles = "admin")]
    [ProducesResponseType(typeof(CarResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreateCar([FromBody] CarRequest car, CancellationToken cancellationToken)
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
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [Authorize(Roles = "admin")]
    [ProducesResponseType(typeof(CarResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateCar(int id, [FromBody] CarRequest car, CancellationToken cancellationToken)
    {
        try
        {
            var updatedCar = await _carService.UpdateCarAsync(id, car, cancellationToken);
            return updatedCar is null ? NotFound() : Ok(updatedCar);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
    }

    [HttpDelete("{id:int}")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [Authorize(Roles = "admin")]
    [ProducesResponseType(typeof(SimpleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteCar(int id, CancellationToken cancellationToken)
    {
        var deleted = await _carService.DeleteCarAsync(id, cancellationToken);
        return deleted
            ? Ok(new SimpleResponse
            {
                Id = id,
                Links =
                [
                    new()
                    {
                        Rel = "cars",
                        Href = Url.Link(nameof(GetCarsPage), null)
                            ?? throw new InvalidOperationException("Could not generate the cars collection link."),
                        Method = "GET"
                    }
                ]
            })
            : NotFound();
    }
}
