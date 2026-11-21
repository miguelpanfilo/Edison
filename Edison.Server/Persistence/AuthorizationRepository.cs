using Edison.Common.Models;
using Edison.Server.Persistence.Interfaces;
using MySqlConnector;

namespace Edison.Server.Persistence;

public class AuthorizationRepository : IAuthorizationRepository
{
    private readonly DatabaseConnection _db;

    public AuthorizationRepository(DatabaseConnection db)
    {
        _db = db;
    }

    public async Task<AuthorizationResult> AuthorizeAsync(Guid attemptId, Guid reservationId, string username)
    {
        await using MySqlConnection checkConn = await _db.OpenAsync();
        AuthorizedAttemptDto? existing = await ReadByAttemptIdAsync(checkConn, attemptId);
        if (existing != null)
        {
            if (existing.ReservationId != reservationId ||
                !string.Equals(existing.Username, username, StringComparison.OrdinalIgnoreCase))
                return new AuthorizationResult(AuthorizationResultCode.ConflictingAttempt);
            return new AuthorizationResult(AuthorizationResultCode.AlreadyAuthorized, existing.AuthorizedAmount);
        }

        await using MySqlConnection conn = await _db.OpenAsync();
        await using MySqlTransaction tx = await conn.BeginTransactionAsync();

        (ReservationDto? reservation, _) = await ReadReservationForUpdateAsync(conn, tx, reservationId);
        if (reservation is null)
        {
            await tx.RollbackAsync();
            return new AuthorizationResult(AuthorizationResultCode.ReservationNotFound);
        }

        if (!string.Equals(reservation.RequestingUsername, username, StringComparison.OrdinalIgnoreCase))
        {
            await tx.RollbackAsync();
            return new AuthorizationResult(AuthorizationResultCode.WrongOwner);
        }

        if (reservation.State == ReservationState.Sold)
        {
            await tx.RollbackAsync();
            return new AuthorizationResult(AuthorizationResultCode.AlreadySold);
        }

        if (reservation.State != ReservationState.Confirmed)
        {
            await tx.RollbackAsync();
            return new AuthorizationResult(AuthorizationResultCode.InvalidState);
        }

        if (reservation.ReservedPrice is null)
        {
            await tx.RollbackAsync();
            return new AuthorizationResult(AuthorizationResultCode.AmountNotAvailable);
        }

        try
        {
            await InsertAttemptAsync(conn, tx, attemptId, reservationId, username, reservation.ReservedPrice.Value, Now());
            await tx.CommitAsync();
            return new AuthorizationResult(AuthorizationResultCode.Authorized, reservation.ReservedPrice.Value);
        }
        catch (MySqlException ex) when (ex.Number == 1062)
        {
            await tx.RollbackAsync();
            await using MySqlConnection rereadConn = await _db.OpenAsync();
            AuthorizedAttemptDto? saved = await ReadByAttemptIdAsync(rereadConn, attemptId);
            if (saved == null)
                return new AuthorizationResult(AuthorizationResultCode.ConflictingAttempt);
            if (saved.ReservationId != reservationId ||
                !string.Equals(saved.Username, username, StringComparison.OrdinalIgnoreCase))
                return new AuthorizationResult(AuthorizationResultCode.ConflictingAttempt);
            return new AuthorizationResult(AuthorizationResultCode.AlreadyAuthorized, saved.AuthorizedAmount);
        }
    }

    public async Task<AuthorizationResult> CheckEligibilityAsync(Guid reservationId, string username)
    {
        await using MySqlConnection conn = await _db.OpenAsync();
        ReservationDto? reservation = await ReadReservationAsync(conn, reservationId);
        if (reservation is null ||
            !string.Equals(reservation.RequestingUsername, username, StringComparison.OrdinalIgnoreCase))
            return new AuthorizationResult(AuthorizationResultCode.ReservationNotFound);

        if (reservation.State == ReservationState.Sold)
            return new AuthorizationResult(AuthorizationResultCode.AlreadySold);

        if (reservation.State != ReservationState.Confirmed)
            return new AuthorizationResult(AuthorizationResultCode.InvalidState);

        if (reservation.ReservedPrice is null)
            return new AuthorizationResult(AuthorizationResultCode.AmountNotAvailable);

        if (await HasActiveAttemptAsync(conn, reservationId))
            return new AuthorizationResult(AuthorizationResultCode.ConflictingAttempt);

        return new AuthorizationResult(AuthorizationResultCode.Eligible, reservation.ReservedPrice.Value);
    }

    public async Task<AuthorizedAttemptDto?> GetByAttemptIdAsync(Guid attemptId)
    {
        await using MySqlConnection conn = await _db.OpenAsync();
        return await ReadByAttemptIdAsync(conn, attemptId);
    }

    public async Task<AuthorizedAttemptDto?> GetActiveAttemptByIdAsync(Guid attemptId)
    {
        await using MySqlConnection conn = await _db.OpenAsync();
        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.CommandText =
            "SELECT aa.AttemptId, aa.ReservationId, aa.RequestingUsername, aa.AuthorizedAmount, aa.AuthorizedAt " +
            "FROM AuthorizedAttempts aa " +
            "INNER JOIN ActiveAttempts act ON act.AttemptId = aa.AttemptId AND act.ReservationId = aa.ReservationId " +
            "WHERE aa.AttemptId = @id";
        cmd.Parameters.AddWithValue("@id", attemptId.ToString());
        await using MySqlDataReader reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return null;
        return new AuthorizedAttemptDto(
            reader.GetGuid("AttemptId"),
            reader.GetGuid("ReservationId"),
            reader.GetString("RequestingUsername"),
            reader.GetInt32("AuthorizedAmount"),
            reader.GetDateTime("AuthorizedAt"));
    }

    public async Task<ReleaseResult> ReleaseAttemptAsync(Guid attemptId, Guid reservationId)
    {
        await using MySqlConnection conn = await _db.OpenAsync();

        AuthorizedAttemptDto? history = await ReadByAttemptIdAsync(conn, attemptId);
        if (history is null)
            return new ReleaseResult(ReleaseResultCode.AttemptNotFound);
        if (history.ReservationId != reservationId)
            return new ReleaseResult(ReleaseResultCode.WrongAttempt);

        ReservationDto? reservation = await ReadReservationAsync(conn, reservationId);
        if (reservation?.State == ReservationState.Sold)
            return new ReleaseResult(ReleaseResultCode.AlreadySold);

        await using MySqlCommand deleteCmd = conn.CreateCommand();
        deleteCmd.CommandText =
            "DELETE FROM ActiveAttempts WHERE ReservationId = @reservationId AND AttemptId = @attemptId";
        deleteCmd.Parameters.AddWithValue("@reservationId", reservationId.ToString());
        deleteCmd.Parameters.AddWithValue("@attemptId", attemptId.ToString());
        int affected = await deleteCmd.ExecuteNonQueryAsync();
        if (affected == 1)
            return new ReleaseResult(ReleaseResultCode.Released);

        await using MySqlCommand checkCmd = conn.CreateCommand();
        checkCmd.CommandText =
            "SELECT 1 FROM ActiveAttempts WHERE ReservationId = @reservationId";
        checkCmd.Parameters.AddWithValue("@reservationId", reservationId.ToString());
        bool anotherActive = await checkCmd.ExecuteScalarAsync() is not null;
        return anotherActive
            ? new ReleaseResult(ReleaseResultCode.WrongAttempt)
            : new ReleaseResult(ReleaseResultCode.AlreadyReleased);
    }

    private static async Task<AuthorizedAttemptDto?> ReadByAttemptIdAsync(MySqlConnection conn, Guid attemptId)
    {
        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.CommandText =
            "SELECT AttemptId, ReservationId, RequestingUsername, AuthorizedAmount, AuthorizedAt " +
            "FROM AuthorizedAttempts WHERE AttemptId = @id";
        cmd.Parameters.AddWithValue("@id", attemptId.ToString());
        await using MySqlDataReader reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return null;
        return new AuthorizedAttemptDto(
            reader.GetGuid("AttemptId"),
            reader.GetGuid("ReservationId"),
            reader.GetString("RequestingUsername"),
            reader.GetInt32("AuthorizedAmount"),
            reader.GetDateTime("AuthorizedAt"));
    }

    private static async Task<bool> HasActiveAttemptAsync(MySqlConnection conn, Guid reservationId)
    {
        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT 1 FROM ActiveAttempts WHERE ReservationId = @id LIMIT 1";
        cmd.Parameters.AddWithValue("@id", reservationId.ToString());
        return await cmd.ExecuteScalarAsync() is not null;
    }

    private static async Task<ReservationDto?> ReadReservationAsync(MySqlConnection conn, Guid reservationId)
    {
        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.CommandText =
            "SELECT Id, VehicleModelName, RequestingUsername, CreationDate, State, LastUpdateDate, ReservedPrice " +
            "FROM Reservas WHERE Id = @id";
        cmd.Parameters.AddWithValue("@id", reservationId.ToString());
        await using MySqlDataReader reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return null;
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

    private static async Task<(ReservationDto? Reservation, long Version)> ReadReservationForUpdateAsync(
        MySqlConnection conn, MySqlTransaction tx, Guid reservationId)
    {
        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText =
            "SELECT Id, VehicleModelName, RequestingUsername, CreationDate, State, LastUpdateDate, ReservedPrice, Version " +
            "FROM Reservas WHERE Id = @id FOR UPDATE";
        cmd.Parameters.AddWithValue("@id", reservationId.ToString());
        await using MySqlDataReader reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return (null, 0);
        return (new ReservationDto
        {
            Id = reader.GetGuid("Id"),
            VehicleModelName = reader.GetString("VehicleModelName"),
            RequestingUsername = reader.GetString("RequestingUsername"),
            CreationDate = reader.GetDateTime("CreationDate"),
            State = (ReservationState)reader.GetInt32("State"),
            LastUpdateDate = reader.GetDateTime("LastUpdateDate"),
            ReservedPrice = reader.IsDBNull(reader.GetOrdinal("ReservedPrice")) ? null : reader.GetInt32("ReservedPrice")
        }, reader.GetInt64("Version"));
    }

    private static DateTime Now()
    {
        DateTime now = DateTime.Now;
        return new DateTime(now.Ticks - now.Ticks % TimeSpan.TicksPerSecond);
    }

    private static async Task InsertAttemptAsync(MySqlConnection conn, MySqlTransaction tx,
        Guid attemptId, Guid reservationId, string username, int amount, DateTime authorizedAt)
    {
        await using MySqlCommand historyCmd = conn.CreateCommand();
        historyCmd.Transaction = tx;
        historyCmd.CommandText =
            "INSERT INTO AuthorizedAttempts (AttemptId, ReservationId, RequestingUsername, AuthorizedAmount, AuthorizedAt) " +
            "VALUES (@attemptId, @reservationId, @username, @amount, @authorizedAt)";
        historyCmd.Parameters.AddWithValue("@attemptId", attemptId.ToString());
        historyCmd.Parameters.AddWithValue("@reservationId", reservationId.ToString());
        historyCmd.Parameters.AddWithValue("@username", username);
        historyCmd.Parameters.AddWithValue("@amount", amount);
        historyCmd.Parameters.AddWithValue("@authorizedAt", authorizedAt);
        await historyCmd.ExecuteNonQueryAsync();

        await using MySqlCommand activeCmd = conn.CreateCommand();
        activeCmd.Transaction = tx;
        activeCmd.CommandText =
            "INSERT INTO ActiveAttempts (ReservationId, AttemptId) VALUES (@reservationId, @attemptId)";
        activeCmd.Parameters.AddWithValue("@reservationId", reservationId.ToString());
        activeCmd.Parameters.AddWithValue("@attemptId", attemptId.ToString());
        await activeCmd.ExecuteNonQueryAsync();
    }
}
