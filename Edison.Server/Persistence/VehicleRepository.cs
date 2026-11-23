using Edison.Common.Events;
using Edison.Common.Models;
using Edison.Server.Events;
using Edison.Server.Persistence.Interfaces;
using MySqlConnector;

namespace Edison.Server.Persistence;

public class VehicleRepository : IVehicleRepository
{
    private readonly DatabaseConnection _db;
    private readonly IOutboxRepository _outbox;
    private readonly SemaphoreSlim _writeLock = new(1, 1);

    public VehicleRepository(DatabaseConnection db, IOutboxRepository outbox)
    {
        _db = db;
        _outbox = outbox;
    }

    public async Task<bool> TryAddAsync(VehicleDto vehicle)
    {
        await _writeLock.WaitAsync();
        try
        {
            await using MySqlConnection conn = await _db.OpenAsync();
            await using MySqlTransaction tx = await conn.BeginTransactionAsync();
            await using MySqlCommand cmd = conn.CreateCommand();
            cmd.Transaction = tx;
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
                if (await cmd.ExecuteNonQueryAsync() != 1)
                    return false;
            }
            catch (MySqlException ex) when (ex.Number == 1062)
            {
                return false;
            }

            await _outbox.AddAsync(conn, tx, EventExchanges.Vehicles,
                EventFactory.Vehicle(EventTypes.VehicleCreated, vehicle, 1));
            await tx.CommitAsync();
            return true;
        }
        finally
        {
            _writeLock.Release();
        }
    }

    public async Task<bool> TryReactivateAsync(VehicleDto vehicle)
    {
        await _writeLock.WaitAsync();
        try
        {
            await using MySqlConnection conn = await _db.OpenAsync();
            await using MySqlTransaction tx = await conn.BeginTransactionAsync();
            await using MySqlCommand cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText =
                "UPDATE Vehiculos SET Description = @description, Price = @price, " +
                "PromisedDeliveryDate = @date, Stock = @stock, IsActive = 1, Version = Version + 1 " +
                "WHERE ModelName = @modelName AND IsActive = 0 AND ReservedUnits = 0 " +
                "AND BINARY CreatorUsername = BINARY @creator";
            cmd.Parameters.AddWithValue("@modelName", vehicle.ModelName);
            cmd.Parameters.AddWithValue("@description", vehicle.Description);
            cmd.Parameters.AddWithValue("@price", vehicle.Price);
            cmd.Parameters.AddWithValue("@date", vehicle.PromisedDeliveryDate);
            cmd.Parameters.AddWithValue("@stock", vehicle.Stock);
            cmd.Parameters.AddWithValue("@creator", vehicle.CreatorUsername);
            if (await cmd.ExecuteNonQueryAsync() != 1)
                return false;

            (VehicleDto? current, long version) = await ReadForUpdateAsync(conn, tx, vehicle.ModelName);
            await _outbox.AddAsync(conn, tx, EventExchanges.Vehicles,
                EventFactory.Vehicle(EventTypes.VehicleReactivated, current!, version));
            await tx.CommitAsync();
            return true;
        }
        finally
        {
            _writeLock.Release();
        }
    }

    public async Task<bool> TryUpdateAsync(string modelName, Func<VehicleDto, bool> update, bool validateStock = false,
        bool publishEvent = false)
    {
        await _writeLock.WaitAsync();
        try
        {
            await using MySqlConnection conn = await _db.OpenAsync();
            await using MySqlTransaction tx = await conn.BeginTransactionAsync();
            (VehicleDto? vehicle, long version) = await ReadForUpdateAsync(conn, tx, modelName);
            if (vehicle is null || !vehicle.IsActive || !update(vehicle))
                return false;

            await using MySqlCommand cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText =
                "UPDATE Vehiculos SET Description = @description, Price = @price, PromisedDeliveryDate = @date, " +
                "Stock = @stock, ImagePath = @imagePath, CreatorUsername = @creator, Version = Version + @increment " +
                "WHERE ModelName = @modelName AND IsActive = 1 " +
                "AND (@validateStock = 0 OR (Stock - ReservedUnits > 0 AND @stock > ReservedUnits))";
            cmd.Parameters.AddWithValue("@modelName", modelName);
            cmd.Parameters.AddWithValue("@validateStock", validateStock);
            cmd.Parameters.AddWithValue("@increment", publishEvent ? 1 : 0);
            cmd.Parameters.AddWithValue("@description", vehicle.Description);
            cmd.Parameters.AddWithValue("@price", vehicle.Price);
            cmd.Parameters.AddWithValue("@date", vehicle.PromisedDeliveryDate);
            cmd.Parameters.AddWithValue("@stock", vehicle.Stock);
            cmd.Parameters.AddWithValue("@imagePath", (object?)vehicle.ImagePath ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@creator", vehicle.CreatorUsername);
            if (await cmd.ExecuteNonQueryAsync() != 1)
                return false;

            if (publishEvent)
                await _outbox.AddAsync(conn, tx, EventExchanges.Vehicles,
                    EventFactory.Vehicle(EventTypes.VehicleModified, vehicle, version + 1));
            await tx.CommitAsync();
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
            await using MySqlTransaction tx = await conn.BeginTransactionAsync();
            (VehicleDto? vehicle, long version) = await ReadForUpdateAsync(conn, tx, modelName);
            if (vehicle is null || !vehicle.IsActive || !predicate(vehicle))
                return (false, null);

            await using MySqlCommand cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText =
                "UPDATE Vehiculos SET IsActive = 0, ReservedUnits = 0, ImagePath = NULL, Version = Version + 1 " +
                "WHERE ModelName = @modelName AND IsActive = 1 AND CreatorUsername = @creator " +
                "AND NOT EXISTS (SELECT 1 FROM Reservas WHERE VehicleModelName = @modelName " +
                "AND State IN (@pending, @confirmed))";
            cmd.Parameters.AddWithValue("@modelName", modelName);
            cmd.Parameters.AddWithValue("@creator", vehicle.CreatorUsername);
            cmd.Parameters.AddWithValue("@pending", (int)ReservationState.Pending);
            cmd.Parameters.AddWithValue("@confirmed", (int)ReservationState.Confirmed);
            if (await cmd.ExecuteNonQueryAsync() != 1)
                return (false, null);

            vehicle.IsActive = false;
            vehicle.ReservedUnits = 0;
            await _outbox.AddAsync(conn, tx, EventExchanges.Vehicles,
                EventFactory.Vehicle(EventTypes.VehicleDeleted, vehicle, version + 1));
            await tx.CommitAsync();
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

    public async Task<IReadOnlyList<VehicleDto>> GetAllAsync()
    {
        await using MySqlConnection conn = await _db.OpenAsync();
        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.CommandText =
            "SELECT ModelName, Description, Price, PromisedDeliveryDate, Stock, ReservedUnits, ImagePath, CreatorUsername, IsActive, Version " +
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
            "SELECT ModelName, Description, Price, PromisedDeliveryDate, Stock, ReservedUnits, ImagePath, CreatorUsername, IsActive, Version " +
            "FROM Vehiculos WHERE ModelName = @modelName";
        cmd.Parameters.AddWithValue("@modelName", modelName);
        await using MySqlDataReader reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? MapRow(reader) : null;
    }

    private static async Task<(VehicleDto? Vehicle, long Version)> ReadForUpdateAsync(MySqlConnection conn,
        MySqlTransaction tx, string modelName)
    {
        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText =
            "SELECT ModelName, Description, Price, PromisedDeliveryDate, Stock, ReservedUnits, ImagePath, CreatorUsername, IsActive, Version " +
            "FROM Vehiculos WHERE ModelName = @modelName FOR UPDATE";
        cmd.Parameters.AddWithValue("@modelName", modelName);
        await using MySqlDataReader reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return (null, 0);
        VehicleDto vehicle = MapRow(reader);
        return (vehicle, vehicle.Version);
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
            CreatorUsername = reader.GetString("CreatorUsername"),
            IsActive = reader.GetBoolean("IsActive"),
            Version = reader.GetInt64("Version")
        };
    }
}
