using BachelorProduct.Api.Data;
using BachelorProduct.Contracts.V1;
using Microsoft.EntityFrameworkCore;
using CarModel = BachelorProduct.Contracts.Models.Car;
using CarPage = BachelorProduct.Contracts.Models.PagedResponse<BachelorProduct.Contracts.Models.Car>;

namespace BachelorProduct.Api.Repositories;

public class CarRepository
{
    private readonly AppDbContext _db;

    public CarRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<CarPage> GetCarsPageAsync(int page, int pageSize, CancellationToken cancellationToken)
    {
        var totalCount = await _db.Cars.CountAsync(cancellationToken);
        var cars = await _db.Cars
            .AsNoTracking()
            .OrderBy(car => car.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new CarPage { Results = cars, Page = page, PageSize = pageSize, TotalCount = totalCount };
    }

    public async Task<CarModel?> GetCarByIdAsync(int id, CancellationToken cancellationToken)
    {
        return await _db.Cars
            .AsNoTracking()
            .FirstOrDefaultAsync(car => car.Id == id, cancellationToken);
    }

    public async Task<CarModel> CreateCarAsync(CarModel car, CancellationToken cancellationToken)
    {
        var newCar = new CarModel
        {
            Manufacturer = car.Manufacturer,
            Name = car.Name,
            Price = car.Price,
            Year = car.Year
        };

        _db.Cars.Add(newCar);
        await _db.SaveChangesAsync(cancellationToken);
        return newCar;
    }

    public async Task<bool> UpdateCarAsync(int id, CarModel car, CancellationToken cancellationToken)
    {
        var savedCar = await _db.Cars.FindAsync([id], cancellationToken);
        if (savedCar is null)
        {
            return false;
        }

        savedCar.Manufacturer = car.Manufacturer;
        savedCar.Name = car.Name;
        savedCar.Price = car.Price;
        savedCar.Year = car.Year;

        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteCarAsync(int id, CancellationToken cancellationToken)
    {
        var savedCar = await _db.Cars.FindAsync([id], cancellationToken);
        if (savedCar is null)
        {
            return false;
        }

        _db.Cars.Remove(savedCar);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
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
