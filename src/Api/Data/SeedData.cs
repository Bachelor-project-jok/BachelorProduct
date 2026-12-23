using BachelorProduct.Contracts.Models;

namespace BachelorProduct.Api.Data;

public static class SeedData
{
    private const int CarCount = 400;
    private const int FirstCarId = 1001;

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

    public static void SeedCars(AppDbContext db)
    {
        var savedIds = db.Cars.Select(car => car.Id).ToHashSet();

        // A fixed seed gives everyone on the team the same "random" cars.
        var random = new Random(12345);

        for (int i = 0; i < CarCount; i++)
        {
            var (manufacturer, models) = CarModels[random.Next(CarModels.Length)];

            var car = new CarModel
            {
                Id = FirstCarId + i,
                Manufacturer = manufacturer,
                Name = models[random.Next(models.Length)],
                Year = random.Next(2000, 2027),
                Price = random.Next(20, 801) * 1000
            };

            if (!savedIds.Contains(car.Id))
            {
                db.Cars.Add(car);
            }
        }

        db.SaveChanges();
    }
}
