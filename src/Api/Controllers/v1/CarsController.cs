using BachelorProduct.Api.Repositories;
using BachelorProduct.Contracts.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BachelorProduct.Api.Controllers.v1;

[ApiController]
[Authorize]
[Route("api/v1/cars")]
public class CarsController : ControllerBase
{
    private readonly CarRepository _carRepository;

    public CarsController(CarRepository carRepository)
    {
        _carRepository = carRepository;
    }

    // Returns all cars from the SQLite database.
    // WorkerHost copies them there from the DLL when the API starts.
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType(typeof(List<Car>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllCars(CancellationToken cancellationToken)
    {
        var cars = await _carRepository.GetAllCarsAsync(cancellationToken);
        return Ok(cars);
    }
}
