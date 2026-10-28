using Edison.Common.Models;
using Edison.Server.Persistence.Interfaces;

namespace Edison.Server.Persistence;

public static class SampleDataSeeder
{
    public static async Task<bool> LoadAsync(DatabaseConnection db, IUserRepository users, IVehicleRepository vehicles)
    {
        await using (var connection = await db.OpenAsync())
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT EXISTS(SELECT 1 FROM Usuarios) OR EXISTS(SELECT 1 FROM Vehiculos) " +
                                  "OR EXISTS(SELECT 1 FROM Reservas) OR EXISTS(SELECT 1 FROM Historial)";
            if (Convert.ToBoolean(await command.ExecuteScalarAsync()))
                return false;
        }

        foreach (string username in new[] { "demo1", "demo2", "demo3" })
            await users.AddAsync(new UserDto { Username = username, Password = "demo1234" });

        await vehicles.TryAddAsync(new VehicleDto
        {
            ModelName = "BYD Dolphin",
            Description = "Hatchback eléctrico para pruebas de reservas",
            Price = 28000,
            PromisedDeliveryDate = new DateTime(2027, 1, 15),
            Stock = 4,
            CreatorUsername = "demo1"
        });

        await vehicles.TryAddAsync(new VehicleDto
        {
            ModelName = "Tesla Model 3",
            Description = "Sedán eléctrico para pruebas de catálogo",
            Price = 42000,
            PromisedDeliveryDate = new DateTime(2027, 2, 15),
            Stock = 3,
            CreatorUsername = "demo2"
        });

        await vehicles.TryAddAsync(new VehicleDto
        {
            ModelName = "Renault Kwid E-Tech",
            Description = "Compacto eléctrico para pruebas de stock",
            Price = 23000,
            PromisedDeliveryDate = new DateTime(2027, 3, 15),
            Stock = 2,
            CreatorUsername = "demo3"
        });
        return true;
    }
}
