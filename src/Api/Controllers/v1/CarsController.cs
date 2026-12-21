using BachelorProduct.Api.Data;
using BachelorProduct.Contracts.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BachelorProduct.Api.Controllers.v1;

[ApiController]
[Authorize]
[Route("api/v1/cars")]
public class CarsController : ControllerBase
{
    private readonly AppDbContext _db;

    public CarsController(AppDbContext db)
    {
        _db = db;
    }

    // Returns all cars from the SQLite database.
    // WorkerHost copies them there from the DLL when the API starts.
    [HttpGet]
    [ProducesResponseType(typeof(List<Car>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllCars(CancellationToken cancellationToken)
    {
        var cars = await _db.Cars
            .AsNoTracking()
            .OrderBy(car => car.Id)
            .ToListAsync(cancellationToken);

        return Ok(cars);
    }
}
