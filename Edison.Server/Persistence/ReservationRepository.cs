using Edison.Common.Events;
using Edison.Common.Models;
using Edison.Server.Events;
using Edison.Server.Persistence.Interfaces;
using MySqlConnector;

namespace Edison.Server.Persistence;

public class ReservationRepository : IReservationRepository
{
    private readonly DatabaseConnection _db;
    private readonly IOutboxRepository _outbox;

    public ReservationRepository(DatabaseConnection db, IOutboxRepository outbox)
    {
        _db = db;
        _outbox = outbox;
    }

    public async Task AddAsync(ReservationDto reservation)
    {
        await using MySqlConnection conn = await _db.OpenAsync();
        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.CommandText =
            "INSERT INTO Reservas (Id, VehicleModelName, RequestingUsername, CreationDate, State, LastUpdateDate, ReservedPrice) " +
            "VALUES (@id, @vehicle, @username, @creation, @state, @lastUpdate, NULL)";
        cmd.Parameters.AddWithValue("@id", reservation.Id.ToString());
        cmd.Parameters.AddWithValue("@vehicle", reservation.VehicleModelName);
        cmd.Parameters.AddWithValue("@username", reservation.RequestingUsername);
        cmd.Parameters.AddWithValue("@creation", reservation.CreationDate);
        cmd.Parameters.AddWithValue("@state", (int)reservation.State);
        cmd.Parameters.AddWithValue("@lastUpdate", reservation.LastUpdateDate);
        await cmd.ExecuteNonQueryAsync();
        ReservationDto? stored = await ReadByIdAsync(conn, reservation.Id);
        reservation.ReservedPrice = stored!.ReservedPrice;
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
            "SELECT Id, VehicleModelName, RequestingUsername, CreationDate, State, LastUpdateDate, ReservedPrice " +
            "FROM Reservas WHERE RequestingUsername = @username";
        cmd.Parameters.AddWithValue("@username", username);
        await using MySqlDataReader reader = await cmd.ExecuteReaderAsync();
        var result = new List<ReservationDto>();
        while (await reader.ReadAsync())
            result.Add(MapRow(reader));
        return result;
    }

    public async Task<bool> TryResolveAsync(Guid id, ReservationState state, DateTime resolvedAt)
    {
        if (state is not (ReservationState.Confirmed or ReservationState.Rejected))
            throw new ArgumentOutOfRangeException(nameof(state));

        await using MySqlConnection conn = await _db.OpenAsync();
        await using MySqlTransaction tx = await conn.BeginTransactionAsync();
        (ReservationDto? reservation, long version) = await ReadForUpdateAsync(conn, tx, id);
        if (reservation is null || reservation.State != ReservationState.Pending)
            return false;

        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText =
            "UPDATE Reservas SET State = @state, LastUpdateDate = @lastUpdate, Version = Version + 1 " +
            "WHERE Id = @id AND State = @pending";
        cmd.Parameters.AddWithValue("@id", id.ToString());
        cmd.Parameters.AddWithValue("@state", (int)state);
        cmd.Parameters.AddWithValue("@lastUpdate", resolvedAt);
        cmd.Parameters.AddWithValue("@pending", (int)ReservationState.Pending);
        if (await cmd.ExecuteNonQueryAsync() != 1)
            return false;

        if (state == ReservationState.Confirmed)
        {
            reservation.State = state;
            reservation.LastUpdateDate = resolvedAt;
            await _outbox.AddAsync(conn, tx, EventExchanges.Reservations,
                EventFactory.Reservation(EventTypes.ReservationConfirmed, reservation, ReservationState.Pending, version + 1));
        }
        await tx.CommitAsync();
        return true;
    }

    public async Task<(bool Cancelled, string? VehicleModelName)> TryCancelAsync(Guid id, string username)
    {
        await using MySqlConnection conn = await _db.OpenAsync();
        await using MySqlTransaction tx = await conn.BeginTransactionAsync();
        (ReservationDto? reservation, long version) = await ReadForUpdateAsync(conn, tx, id);
        if (reservation is null ||
            !string.Equals(reservation.RequestingUsername, username, StringComparison.OrdinalIgnoreCase) ||
            reservation.State is not (ReservationState.Pending or ReservationState.Confirmed))
            return (false, null);

        if (await HasActiveAuthorizationAsync(conn, tx, id))
            return (false, null);

        ReservationState previousState = reservation.State;
        DateTime now = DateTime.Now;
        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText =
            "UPDATE Reservas SET State = @cancelled, LastUpdateDate = @now, Version = Version + 1 " +
            "WHERE Id = @id AND State IN (0, 1)";
        cmd.Parameters.AddWithValue("@id", id.ToString());
        cmd.Parameters.AddWithValue("@cancelled", (int)ReservationState.Cancelled);
        cmd.Parameters.AddWithValue("@now", now);
        if (await cmd.ExecuteNonQueryAsync() != 1)
            return (false, null);

        reservation.State = ReservationState.Cancelled;
        reservation.LastUpdateDate = now;
        await _outbox.AddAsync(conn, tx, EventExchanges.Reservations,
            EventFactory.Reservation(EventTypes.ReservationCancelled, reservation, previousState, version + 1));
        await tx.CommitAsync();
        return (true, reservation.VehicleModelName);
    }

    private static async Task<ReservationDto?> ReadByIdAsync(MySqlConnection conn, Guid id)
    {
        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.CommandText =
            "SELECT Id, VehicleModelName, RequestingUsername, CreationDate, State, LastUpdateDate, ReservedPrice " +
            "FROM Reservas WHERE Id = @id";
        cmd.Parameters.AddWithValue("@id", id.ToString());
        await using MySqlDataReader reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? MapRow(reader) : null;
    }

    private static async Task<bool> HasActiveAuthorizationAsync(MySqlConnection conn, MySqlTransaction tx, Guid reservationId)
    {
        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "SELECT 1 FROM AuthorizedAttempts WHERE ReservationId = @id LIMIT 1";
        cmd.Parameters.AddWithValue("@id", reservationId.ToString());
        return await cmd.ExecuteScalarAsync() is not null;
    }

    private static async Task<(ReservationDto? Reservation, long Version)> ReadForUpdateAsync(MySqlConnection conn,
        MySqlTransaction tx, Guid id)
    {
        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText =
            "SELECT Id, VehicleModelName, RequestingUsername, CreationDate, State, LastUpdateDate, ReservedPrice, Version " +
            "FROM Reservas WHERE Id = @id FOR UPDATE";
        cmd.Parameters.AddWithValue("@id", id.ToString());
        await using MySqlDataReader reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? (MapRow(reader), reader.GetInt64("Version")) : (null, 0);
    }

    private static ReservationDto MapRow(MySqlDataReader reader)
    {
        return new ReservationDto
        {
            Id = reader.GetGuid("Id"),
            VehicleModelName = reader.GetString("VehicleModelName"),
            RequestingUsername = reader.GetString("RequestingUsername"),
            CreationDate = reader.GetDateTime("CreationDate"),
            State = (ReservationState)reader.GetInt32("State"),
            LastUpdateDate = reader.GetDateTime("LastUpdateDate"),
            ReservedPrice = reader.IsDBNull(reader.GetOrdinal("ReservedPrice")) ? null : reader.GetInt32("ReservedPrice")
        };
    }
}
