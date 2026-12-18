using BachelorProduct.Contracts.Models;
using Microsoft.AspNetCore.Identity;

namespace BachelorProduct.Api.Data;

public static class SeedData
{
    // Test password shared by all seeded users. For local development only.
    private const string TestPassword = "password123";

    private const int CarCount = 400;

    private static readonly (string Manufacturer, string[] Models)[] CarModels =
    [
        ("Audi", ["A3", "A4", "A6", "Q5", "TT"]),
        ("BMW", ["116i", "320d", "530e", "X3", "M4"]),
        ("Ford", ["Fiesta", "Focus", "Mondeo", "Kuga", "Mustang"]),
        ("Honda", ["Civic", "Accord", "Jazz", "CR-V", "HR-V"]),
        ("Mazda", ["2", "3", "6", "CX-5", "MX-5"]),
        ("Mercedes-Benz", ["A180", "C200", "E220", "GLC", "CLA"]),
        ("Tesla", ["Model 3", "Model S", "Model X", "Model Y"]),
        ("Toyota", ["Yaris", "Corolla", "Camry", "RAV4", "Supra"]),
        ("Volkswagen", ["Polo", "Golf", "Passat", "Tiguan", "ID.4"]),
        ("Volvo", ["V40", "V60", "V90", "XC40", "XC90"])
    ];

    // Adds test data to empty tables. Wishlists are left empty.
    public static void Seed(AppDbContext db)
    {
        SeedUsers(db);
        SeedCars(db);
        db.SaveChanges();
    }

    private static void SeedUsers(AppDbContext db)
    {
        if (db.Users.Any())
        {
            return;
        }

        var hasher = new PasswordHasher<User>();

        foreach (var name in new[] { "kader", "olivia", "jeppe" })
        {
            var user = new User { Username = name, Email = $"{name}@mail.com" };
            user.PasswordHash = hasher.HashPassword(user, TestPassword);
            db.Users.Add(user);
        }
    }

    private static void SeedCars(AppDbContext db)
    {
        if (db.Cars.Any())
        {
            return;
        }

        // A fixed seed gives everyone on the team the same "random" cars.
        var random = new Random(12345);

        for (int i = 0; i < CarCount; i++)
        {
            var (manufacturer, models) = CarModels[random.Next(CarModels.Length)];

            db.Cars.Add(new Car
            {
                Manufacturer = manufacturer,
                Name = models[random.Next(models.Length)],
                Year = random.Next(2000, 2027),
                Price = random.Next(20, 801) * 1000
            });
        }
    }
}
