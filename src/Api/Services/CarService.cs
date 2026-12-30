using BachelorProduct.Api.Repositories;
using BachelorProduct.Api.Services.Helpers;
using BachelorProduct.Contracts.Dtos;
using BachelorProduct.Contracts.Models;
using Ganss.Xss;

namespace BachelorProduct.Api.Services;

public class CarService
{
    private readonly CarRepository _carRepository;
    private readonly IHtmlSanitizer _sanitizer;

    public CarService(CarRepository carRepository, IHtmlSanitizer sanitizer)
    {
        _carRepository = carRepository;
        _sanitizer = sanitizer;
    }

    public async Task<PagedResponse<CarResponse>> GetCarsPageAsync(PaginationQuery pagination, string path, bool isAdmin, CancellationToken cancellationToken)
    {
        var cars = await _carRepository.GetCarsPageAsync(pagination.Page, pagination.PageSize, cancellationToken);
        var totalCount = await _carRepository.CountCarsAsync(cancellationToken);

        var response = new PagedResponse<CarResponse>
        {
            Results = cars.Select(car => CarLinks.ToResponse(car, isAdmin)).ToList(),
            Page = pagination.Page,
            PageSize = pagination.PageSize,
            TotalCount = totalCount
        };
        response.Links = PaginationLinks.Create(path, response.Page, response.PageSize, response.TotalPages);

        return response;
    }

    public async Task<CarResponse?> GetCarByIdAsync(int id, bool isAdmin, CancellationToken cancellationToken)
    {
        var car = await _carRepository.GetCarByIdAsync(id, cancellationToken);
        return car is null ? null : CarLinks.ToResponse(car, isAdmin);
    }

    public async Task<CarResponse> CreateCarAsync(CarRequest request, CancellationToken cancellationToken)
    {
        var car = ToModel(request);
        CleanCar(car);
        CheckCar(car);
        var newCar = await _carRepository.CreateCarAsync(car, cancellationToken);
        return CarLinks.ToResponse(newCar, isAdmin: true);
    }

    public async Task<bool> UpdateCarAsync(int id, CarRequest request, CancellationToken cancellationToken)
    {
        var car = ToModel(request);
        CleanCar(car);
        CheckCar(car);
        return await _carRepository.UpdateCarAsync(id, car, cancellationToken);
    }

    public async Task<bool> DeleteCarAsync(int id, CancellationToken cancellationToken)
    {
        return await _carRepository.DeleteCarAsync(id, cancellationToken);
    }

    private static CarModel ToModel(CarRequest request)
    {
        return new CarModel
        {
            Manufacturer = request.Manufacturer,
            Name = request.Name,
            Price = request.Price,
            Year = request.Year
        };
    }

    private void CleanCar(CarModel car)
    {
        car.Manufacturer = _sanitizer.Sanitize(car.Manufacturer);
        car.Name = _sanitizer.Sanitize(car.Name);
    }

    private static void CheckCar(CarModel car)
    {
        if (string.IsNullOrWhiteSpace(car.Manufacturer))
        {
            throw new ArgumentException("Manufacturer cannot be empty.");
        }

        if (car.Manufacturer.Length < 2 || car.Manufacturer.Length > 50)
        {
            throw new ArgumentException("Manufacturer must be between 2 and 50 characters.");
        }

        if (!car.Manufacturer.Any(char.IsLetter))
        {
            throw new ArgumentException("Manufacturer must contain at least one letter.");
        }

        if (string.IsNullOrWhiteSpace(car.Name))
        {
            throw new ArgumentException("Name cannot be empty.");
        }

        if (car.Name.Length > 50)
        {
            throw new ArgumentException("Name cannot be longer than 50 characters.");
        }

        if (!car.Name.Any(char.IsLetterOrDigit))
        {
            throw new ArgumentException("Name must contain at least one letter or number.");
        }

        if (car.Price < 1_000 || car.Price > 1_000_000)
        {
            throw new ArgumentException("Price must be between 1,000 and 1,000,000.");
        }

        if (car.Year < 1900 || car.Year > DateTime.UtcNow.Year + 1)
        {
            throw new ArgumentException("Year must be between 1900 and next year.");
        }
    }
}
