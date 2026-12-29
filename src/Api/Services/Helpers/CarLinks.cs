using BachelorProduct.Contracts.Dtos;
using BachelorProduct.Contracts.Models;

namespace BachelorProduct.Api.Services.Helpers;

public static class CarLinks
{
    public static CarResponse ToResponse(CarModel car, bool isAdmin)
    {
        return new CarResponse
        {
            Id = car.Id,
            Manufacturer = car.Manufacturer,
            Name = car.Name,
            Price = car.Price,
            Year = car.Year,
            Links = Create(car.Id, isAdmin)
        };
    }

    public static CarResponse ToWishlistResponse(CarModel car)
    {
        var response = ToResponse(car, isAdmin: false);
        response.Links =
        [
            new() { Rel = "self", Href = $"/api/v1/cars/{car.Id}", Method = "GET" },
            new() { Rel = "remove-from-wishlist", Href = $"/api/v1/wishlists/cars/{car.Id}", Method = "DELETE" }
        ];

        return response;
    }

    public static List<HateoasLink> Create(int carId, bool isAdmin)
    {
        var carUrl = $"/api/v1/cars/{carId}";
        var wishlistUrl = $"/api/v1/wishlists/cars/{carId}";

        var links = new List<HateoasLink>
        {
            new() { Rel = "self", Href = carUrl, Method = "GET" },
            new() { Rel = "add-to-wishlist", Href = wishlistUrl, Method = "POST" }
        };

        if (isAdmin)
        {
            links.Add(new() { Rel = "update", Href = carUrl, Method = "PUT" });
            links.Add(new() { Rel = "delete", Href = carUrl, Method = "DELETE" });
        }

        return links;
    }
}
