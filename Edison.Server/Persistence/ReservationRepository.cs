using Edison.Common.Models;
using Edison.Server.Persistence.Interfaces;
using MySqlConnector;

namespace Edison.Server.Persistence;

public class ReservationRepository : IReservationRepository
{
    private readonly DatabaseConnection _db;

    public ReservationRepository(DatabaseConnection db)
    {
        _db = db;
    }

    public async Task AddAsync(ReservationDto reservation)
    {
        await using MySqlConnection conn = await _db.OpenAsync();
        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.CommandText =
            "INSERT INTO Reservas (Id, VehicleModelName, RequestingUsername, CreationDate, State, LastUpdateDate) " +
            "VALUES (@id, @vehicle, @username, @creation, @state, @lastUpdate)";
        cmd.Parameters.AddWithValue("@id", reservation.Id.ToString());
        cmd.Parameters.AddWithValue("@vehicle", reservation.VehicleModelName);
        cmd.Parameters.AddWithValue("@username", reservation.RequestingUsername);
        cmd.Parameters.AddWithValue("@creation", reservation.CreationDate);
        cmd.Parameters.AddWithValue("@state", (int)reservation.State);
        cmd.Parameters.AddWithValue("@lastUpdate", reservation.LastUpdateDate);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<ReservationDto?> GetByIdAsync(Guid id)
    {
        await using MySqlConnection conn = await _db.OpenAsync();
        return await ReadByIdAsync(conn, id);
    }

    public async Task<List<ReservationDto>> GetByUsernameAsync(string username)
    {
        await using MySqlConnection conn = await _db.OpenAsync();
        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.CommandText =
            "SELECT Id, VehicleModelName, RequestingUsername, CreationDate, State, LastUpdateDate " +
            "FROM Reservas WHERE RequestingUsername = @username";
        cmd.Parameters.AddWithValue("@username", username);
        await using MySqlDataReader reader = await cmd.ExecuteReaderAsync();
        var result = new List<ReservationDto>();
        while (await reader.ReadAsync())
            result.Add(MapRow(reader));
        return result;
    }

    public async Task<bool> TryUpdateAsync(Guid id, Action<ReservationDto> update)
    {
        await using MySqlConnection conn = await _db.OpenAsync();
        ReservationDto? reservation = await ReadByIdAsync(conn, id);
        if (reservation is null)
            return false;

        update(reservation);

        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.CommandText =
            "UPDATE Reservas SET State = @state, LastUpdateDate = @lastUpdate WHERE Id = @id";
        cmd.Parameters.AddWithValue("@id", id.ToString());
        cmd.Parameters.AddWithValue("@state", (int)reservation.State);
        cmd.Parameters.AddWithValue("@lastUpdate", reservation.LastUpdateDate);
        await cmd.ExecuteNonQueryAsync();
        return true;
    }

    public async Task<(bool Cancelled, string? VehicleModelName)> TryCancelAsync(Guid id, string username)
    {
        await using MySqlConnection conn = await _db.OpenAsync();
        ReservationDto? reservation = await ReadByIdAsync(conn, id);
        if (reservation is null ||
            !string.Equals(reservation.RequestingUsername, username, StringComparison.OrdinalIgnoreCase) ||
            reservation.State is not (ReservationState.Pending or ReservationState.Confirmed))
            return (false, null);

        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.CommandText =
            "UPDATE Reservas SET State = @cancelled, LastUpdateDate = @now " +
            "WHERE Id = @id AND State IN (0, 1)";
        cmd.Parameters.AddWithValue("@id", id.ToString());
        cmd.Parameters.AddWithValue("@cancelled", (int)ReservationState.Cancelled);
        cmd.Parameters.AddWithValue("@now", DateTime.Now);
        int rows = await cmd.ExecuteNonQueryAsync();

        return rows == 1 ? (true, reservation.VehicleModelName) : (false, null);
    }
    
    private static async Task<ReservationDto?> ReadByIdAsync(MySqlConnection conn, Guid id)
    {
        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.CommandText =
            "SELECT Id, VehicleModelName, RequestingUsername, CreationDate, State, LastUpdateDate " +
            "FROM Reservas WHERE Id = @id";
        cmd.Parameters.AddWithValue("@id", id.ToString());
        await using MySqlDataReader reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? MapRow(reader) : null;
    }

    private static ReservationDto MapRow(MySqlDataReader reader)
    {
        return new ReservationDto
        {
            Id = Guid.Parse(reader.GetString("Id")),
            VehicleModelName = reader.GetString("VehicleModelName"),
            RequestingUsername = reader.GetString("RequestingUsername"),
            CreationDate = reader.GetDateTime("CreationDate"),
            State = (ReservationState)reader.GetInt32("State"),
            LastUpdateDate = reader.GetDateTime("LastUpdateDate")
        };
    }
}
