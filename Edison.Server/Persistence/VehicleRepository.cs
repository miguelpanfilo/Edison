using Edison.Common.Models;
using Edison.Server.Persistence.Interfaces;
using MySqlConnector;

namespace Edison.Server.Persistence;

public class VehicleRepository : IVehicleRepository
{
    private readonly DatabaseConnection _db;
    private readonly SemaphoreSlim _writeLock = new(1, 1);

    public VehicleRepository(DatabaseConnection db)
    {
        _db = db;
    }

    public async Task<bool> TryAddAsync(VehicleDto vehicle)
    {
        await _writeLock.WaitAsync();
        try
        {
            await using MySqlConnection conn = await _db.OpenAsync();
            await using MySqlCommand cmd = conn.CreateCommand();
            cmd.CommandText =
                "INSERT INTO Vehiculos (ModelName, Description, Price, PromisedDeliveryDate, Stock, ReservedUnits, ImagePath, CreatorUsername) " +
                "VALUES (@modelName, @description, @price, @date, @stock, @reserved, @imagePath, @creator)";
            cmd.Parameters.AddWithValue("@modelName", vehicle.ModelName);
            cmd.Parameters.AddWithValue("@description", vehicle.Description);
            cmd.Parameters.AddWithValue("@price", vehicle.Price);
            cmd.Parameters.AddWithValue("@date", vehicle.PromisedDeliveryDate);
            cmd.Parameters.AddWithValue("@stock", vehicle.Stock);
            cmd.Parameters.AddWithValue("@reserved", vehicle.ReservedUnits);
            cmd.Parameters.AddWithValue("@imagePath", (object?)vehicle.ImagePath ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@creator", vehicle.CreatorUsername);
            try
            {
                return await cmd.ExecuteNonQueryAsync() == 1;
            }
            catch (MySqlException ex) when (ex.Number == 1062)
            {
                return false;
            }
        }
        finally
        {
            _writeLock.Release();
        }
    }

    public async Task<bool> TryUpdateAsync(string modelName, Action<VehicleDto> update)
    {
        await _writeLock.WaitAsync();
        try
        {
            await using MySqlConnection conn = await _db.OpenAsync();
            VehicleDto? vehicle = await ReadByNameAsync(conn, modelName);
            if (vehicle is null)
                return false;

            update(vehicle);

            await using MySqlCommand cmd = conn.CreateCommand();
            cmd.CommandText =
                "UPDATE Vehiculos SET Description = @description, Price = @price, PromisedDeliveryDate = @date, " +
                "Stock = @stock, ReservedUnits = @reserved, ImagePath = @imagePath, CreatorUsername = @creator " +
                "WHERE ModelName = @modelName";
            cmd.Parameters.AddWithValue("@modelName", modelName);
            cmd.Parameters.AddWithValue("@description", vehicle.Description);
            cmd.Parameters.AddWithValue("@price", vehicle.Price);
            cmd.Parameters.AddWithValue("@date", vehicle.PromisedDeliveryDate);
            cmd.Parameters.AddWithValue("@stock", vehicle.Stock);
            cmd.Parameters.AddWithValue("@reserved", vehicle.ReservedUnits);
            cmd.Parameters.AddWithValue("@imagePath", (object?)vehicle.ImagePath ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@creator", vehicle.CreatorUsername);
            await cmd.ExecuteNonQueryAsync();
            return true;
        }
        finally
        {
            _writeLock.Release();
        }
    }

    public async Task<(bool Removed, VehicleDto? Vehicle)> TryRemoveAsync(string modelName, Func<VehicleDto, bool>
        predicate)
    {
        await _writeLock.WaitAsync();
        try
        {
            await using MySqlConnection conn = await _db.OpenAsync();
            VehicleDto? vehicle = await ReadByNameAsync(conn, modelName);
            if (vehicle is null || !predicate(vehicle))
                return (false, null);

            await using MySqlCommand cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM Vehiculos WHERE ModelName = @modelName";
            cmd.Parameters.AddWithValue("@modelName", modelName);
            await cmd.ExecuteNonQueryAsync();
            return (true, vehicle);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    public async Task<VehicleDto?> GetByNameAsync(string modelName)
    {
        await using MySqlConnection conn = await _db.OpenAsync();
        return await ReadByNameAsync(conn, modelName);
    }

    public async Task<bool> TryReserveUnitAsync(string modelName)
    {
        await _writeLock.WaitAsync();
        try
        {
            await using MySqlConnection conn = await _db.OpenAsync();
            await using MySqlCommand cmd = conn.CreateCommand();
            cmd.CommandText =
                "UPDATE Vehiculos SET ReservedUnits = ReservedUnits + 1 " +
                "WHERE ModelName = @modelName AND Stock - ReservedUnits > 0";
            cmd.Parameters.AddWithValue("@modelName", modelName);
            return await cmd.ExecuteNonQueryAsync() == 1;
        }
        finally
        {
            _writeLock.Release();
        }
    }

    public async Task<bool> TryReleaseUnitAsync(string modelName)
    {
        await _writeLock.WaitAsync();
        try
        {
            await using MySqlConnection conn = await _db.OpenAsync();
            await using MySqlCommand cmd = conn.CreateCommand();
            cmd.CommandText =
                "UPDATE Vehiculos SET ReservedUnits = ReservedUnits - 1 " +
                "WHERE ModelName = @modelName AND ReservedUnits > 0";
            cmd.Parameters.AddWithValue("@modelName", modelName);
            return await cmd.ExecuteNonQueryAsync() == 1;
        }
        finally
        {
            _writeLock.Release();
        }
    }

    public async Task<IReadOnlyList<VehicleDto>> GetAllAsync()
    {
        await using MySqlConnection conn = await _db.OpenAsync();
        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.CommandText =
            "SELECT ModelName, Description, Price, PromisedDeliveryDate, Stock, ReservedUnits, ImagePath, CreatorUsername " +
            "FROM Vehiculos";
        await using MySqlDataReader reader = await cmd.ExecuteReaderAsync();
        var result = new List<VehicleDto>();
        while (await reader.ReadAsync())
            result.Add(MapRow(reader));
        return result.AsReadOnly();
    }

    private static async Task<VehicleDto?> ReadByNameAsync(MySqlConnection conn, string modelName)
    {
        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.CommandText =
            "SELECT ModelName, Description, Price, PromisedDeliveryDate, Stock, ReservedUnits, ImagePath, CreatorUsername " +
            "FROM Vehiculos WHERE ModelName = @modelName";
        cmd.Parameters.AddWithValue("@modelName", modelName);
        await using MySqlDataReader reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? MapRow(reader) : null;
    }

    private static VehicleDto MapRow(MySqlDataReader reader)
    {
        return new VehicleDto
        {
            ModelName = reader.GetString("ModelName"),
            Description = reader.GetString("Description"),
            Price = reader.GetInt32("Price"),
            PromisedDeliveryDate = reader.GetDateTime("PromisedDeliveryDate"),
            Stock = reader.GetInt32("Stock"),
            ReservedUnits = reader.GetInt32("ReservedUnits"),
            ImagePath = reader.IsDBNull(reader.GetOrdinal("ImagePath")) ? null : reader.GetString("ImagePath"),
            CreatorUsername = reader.GetString("CreatorUsername")
        };
    }
}
