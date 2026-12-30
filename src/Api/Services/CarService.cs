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
        var cars = await _carRepository.GetCarsPageAsync(pagination.Limit, pagination.Offset, cancellationToken);
        var totalCount = await _carRepository.CountCarsAsync(cancellationToken);

        var response = new PagedResponse<CarResponse>
        {
            Results = cars.Select(car => CarLinks.ToResponse(car, isAdmin)).ToList(),
            Limit = pagination.Limit,
            Offset = pagination.Offset,
            TotalCount = totalCount
        };
        response.Links = PaginationLinks.Create(path, response.Limit, response.Offset, response.TotalCount);

        if (isAdmin)
        {
            response.Links.Add(new() { Rel = "create", Href = "/api/v1/cars", Method = "POST" });
        }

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
        car.CheckCar();
        var newCar = await _carRepository.CreateCarAsync(car, cancellationToken);
        return CarLinks.ToResponse(newCar, isAdmin: true);
    }

    public async Task<CarResponse?> UpdateCarAsync(int id, CarRequest request, CancellationToken cancellationToken)
    {
        var car = ToModel(request);
        CleanCar(car);
        car.CheckCar();


        var updated = await _carRepository.UpdateCarAsync(id, car, cancellationToken);
        if (!updated)
        {
            return null;
        }


        var updatedCar = await _carRepository.GetCarByIdAsync(id, cancellationToken);
        return updatedCar is null ? null : CarLinks.ToResponse(updatedCar, isAdmin: true);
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

}
