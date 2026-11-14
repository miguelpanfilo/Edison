using Edison.Payments.Persistence.Interfaces;
using MySqlConnector;

namespace Edison.Payments.Persistence;

public class PaymentRepository : IPaymentRepository
{
    private readonly DatabaseConnection _db;

    public PaymentRepository(DatabaseConnection db)
    {
        _db = db;
    }

    public async Task<PaymentAttemptDto?> GetByRequestKeyAsync(string requestKey)
    {
        await using MySqlConnection conn = await _db.OpenAsync();
        return await ReadByRequestKeyAsync(conn, requestKey);
    }

    public async Task<CreateAttemptResult> CreateAsync(
        Guid attemptId, string requestKey, Guid reservationId, string username)
    {
        await using MySqlConnection conn = await _db.OpenAsync();
        try
        {
            await using MySqlCommand cmd = conn.CreateCommand();
            cmd.CommandText =
                "INSERT INTO PaymentAttempts (AttemptId, RequestKey, ReservationId, RequestingUsername, State, CreatedAt) " +
                "VALUES (@attemptId, @requestKey, @reservationId, @username, 0, @createdAt)";
            cmd.Parameters.AddWithValue("@attemptId", attemptId.ToString());
            cmd.Parameters.AddWithValue("@requestKey", requestKey);
            cmd.Parameters.AddWithValue("@reservationId", reservationId.ToString());
            cmd.Parameters.AddWithValue("@username", username);
            cmd.Parameters.AddWithValue("@createdAt", DateTime.Now);
            await cmd.ExecuteNonQueryAsync();

            return new CreateAttemptResult(
                CreateAttemptResultCode.Created,
                new PaymentAttemptDto(attemptId, requestKey, reservationId, username, PaymentState.Pending, DateTime.Now, null));
        }
        catch (MySqlException ex) when (ex.Number == 1062)
        {
            PaymentAttemptDto? existing = await ReadByRequestKeyAsync(conn, requestKey);
            if (existing is null)
                return new CreateAttemptResult(CreateAttemptResultCode.ConflictingRequest, null);

            bool sameContent = existing.ReservationId == reservationId &&
                string.Equals(existing.RequestingUsername, username, StringComparison.OrdinalIgnoreCase);
            return sameContent
                ? new CreateAttemptResult(CreateAttemptResultCode.AlreadyExists, existing)
                : new CreateAttemptResult(CreateAttemptResultCode.ConflictingRequest, null);
        }
    }

    private static async Task<PaymentAttemptDto?> ReadByRequestKeyAsync(MySqlConnection conn, string requestKey)
    {
        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.CommandText =
            "SELECT AttemptId, RequestKey, ReservationId, RequestingUsername, State, CreatedAt, AuthorizedAmount " +
            "FROM PaymentAttempts WHERE RequestKey = @requestKey";
        cmd.Parameters.AddWithValue("@requestKey", requestKey);
        await using MySqlDataReader reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return null;
        return new PaymentAttemptDto(
            reader.GetGuid("AttemptId"),
            reader.GetString("RequestKey"),
            reader.GetGuid("ReservationId"),
            reader.GetString("RequestingUsername"),
            (PaymentState)reader.GetByte("State"),
            reader.GetDateTime("CreatedAt"),
            reader.IsDBNull(reader.GetOrdinal("AuthorizedAmount")) ? null : reader.GetInt32("AuthorizedAmount"));
    }
}
