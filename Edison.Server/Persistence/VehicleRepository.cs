using Edison.Common.Models;
using Edison.Server.Persistence.Interfaces;
using MySqlConnector;

namespace Edison.Server.Persistence;

public class VehicleRepository : IVehicleRepository
{
    private readonly DatabaseConnection _db;

    public VehicleRepository(DatabaseConnection db)
    {
        _db = db;
    }

    public bool TryAdd(VehicleDto vehicle)
    {
        using MySqlConnection conn = _db.Open();
        using MySqlCommand check = conn.CreateCommand();
        check.CommandText = "SELECT EXISTS(SELECT 1 FROM Vehiculos WHERE ModelName = @modelName)";
        check.Parameters.AddWithValue("@modelName", vehicle.ModelName);
        if (Convert.ToInt32(check.ExecuteScalar()) == 1)
            return false;
        
        using MySqlCommand cmd = conn.CreateCommand();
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
        cmd.ExecuteNonQuery();
        return true;
    }

    public bool TryUpdate(string modelName, Action<VehicleDto> update)
    {
        using MySqlConnection conn = _db.Open();
        VehicleDto? vehicle = ReadByName(conn, modelName);
        if (vehicle is null)
            return false;

        update(vehicle);

        using MySqlCommand cmd = conn.CreateCommand();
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
        cmd.ExecuteNonQuery();
        return true;
    }

    public bool TryRemove(string modelName, Func<VehicleDto, bool> predicate, out VehicleDto? removedVehicle)
    {
        using MySqlConnection conn = _db.Open();
        VehicleDto? vehicle = ReadByName(conn, modelName);
        if (vehicle is null || !predicate(vehicle))
        {
            removedVehicle = null;
            return false;
        }

        using MySqlCommand cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM Vehiculos WHERE ModelName = @modelName";
        cmd.Parameters.AddWithValue("@modelName", modelName);
        cmd.ExecuteNonQuery();
        removedVehicle = vehicle;
        return true;
    }

    public VehicleDto? GetByName(string modelName)
    {
        using MySqlConnection conn = _db.Open();
        return ReadByName(conn, modelName);
    }

    public bool TryReserveUnit(string modelName)
    {
        using MySqlConnection conn = _db.Open();
        using MySqlCommand cmd = conn.CreateCommand();
        cmd.CommandText =
            "UPDATE Vehiculos SET ReservedUnits = ReservedUnits + 1 " +
            "WHERE ModelName = @modelName AND Stock - ReservedUnits > 0";
        cmd.Parameters.AddWithValue("@modelName", modelName);
        return cmd.ExecuteNonQuery() == 1;
    }

    public bool TryReleaseUnit(string modelName)
    {
        using MySqlConnection conn = _db.Open();
        using MySqlCommand cmd = conn.CreateCommand();
        cmd.CommandText =
            "UPDATE Vehiculos SET ReservedUnits = ReservedUnits - 1 " +
            "WHERE ModelName = @modelName AND ReservedUnits > 0";
        cmd.Parameters.AddWithValue("@modelName", modelName);
        return cmd.ExecuteNonQuery() == 1;
    }

    public IReadOnlyList<VehicleDto> GetAll()
    {
        using MySqlConnection conn = _db.Open();
        using MySqlCommand cmd = conn.CreateCommand();
        cmd.CommandText =
            "SELECT ModelName, Description, Price, PromisedDeliveryDate, Stock, ReservedUnits, ImagePath, CreatorUsername" +
            "FROM Vehiculos";
        using MySqlDataReader reader = cmd.ExecuteReader();
        var result = new List<VehicleDto>();
        while (reader.Read())
            result.Add(MapRow(reader));
        return result.AsReadOnly();
    }
    
    private static VehicleDto? ReadByName(MySqlConnection conn, string modelName)
    {
        using MySqlCommand cmd = conn.CreateCommand();
        cmd.CommandText =
            "SELECT ModelName, Description, Price, PromisedDeliveryDate, Stock, ReservedUnits, ImagePath, CreatorUsername" +
            "FROM Vehiculos WHERE ModelName = @modelName";
        cmd.Parameters.AddWithValue("@modelName", modelName);
        using MySqlDataReader reader = cmd.ExecuteReader();
        return reader.Read() ? MapRow(reader) : null;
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
