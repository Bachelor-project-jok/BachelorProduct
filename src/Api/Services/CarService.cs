using BachelorProduct.Api.Data;
using BachelorProduct.Contracts.V1;
using CarModel = BachelorProduct.Contracts.Models.Car;

namespace BachelorProduct.Api.Services;

public class CarService
{
    private readonly AppDbContext _db;

    public CarService(AppDbContext db)
    {
        _db = db;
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
