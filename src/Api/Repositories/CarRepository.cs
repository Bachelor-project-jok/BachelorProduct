using BachelorProduct.Api.Data;
using BachelorProduct.Contracts.V1;
using Microsoft.EntityFrameworkCore;
using CarModel = BachelorProduct.Contracts.Models.Car;

namespace BachelorProduct.Api.Repositories;

public class CarRepository
{
    private readonly AppDbContext _db;

    public CarRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<CarModel>> GetAllCarsAsync(CancellationToken cancellationToken)
    {
        return await _db.Cars
            .AsNoTracking()
            .OrderBy(car => car.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task SaveCarsAsync(IEnumerable<Car> cars, CancellationToken cancellationToken)
    {
        foreach (var car in cars)
        {
            var savedCar = await _db.Cars.FindAsync([car.Id], cancellationToken);
            if (savedCar is null)
            {
                savedCar = new CarModel { Id = car.Id };
                _db.Cars.Add(savedCar);
            }

            savedCar.Manufacturer = car.Manufacturer;
            savedCar.Name = car.Name;
            savedCar.Price = car.Price;
            savedCar.Year = car.Year;
        }

        await _db.SaveChangesAsync(cancellationToken);
    }
}
