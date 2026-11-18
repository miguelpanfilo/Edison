using Edison.Payments.Persistence.Interfaces;
using MySqlConnector;

namespace Edison.Payments.Persistence;

public class PaymentRepository : IPaymentRepository
{
    // Each attempt has at most one pending action, so the join returns one row per attempt.
    private const string SelectAttempt =
        "SELECT pa.AttemptId, pa.RequestKey, pa.ReservationId, pa.RequestingUsername, pa.State, pa.CreatedAt, " +
        "pa.AuthorizedAmount, pa.ChosenOutcome, pa.DenialCode, pa.ProcessedAt, ppa.ActionType AS PendingAction " +
        "FROM PaymentAttempts pa " +
        "LEFT JOIN PendingPaymentActions ppa ON ppa.AttemptId = pa.AttemptId ";

    private readonly DatabaseConnection _db;

    public PaymentRepository(DatabaseConnection db)
    {
        _db = db;
    }

    public async Task<PaymentAttemptDto?> GetByRequestKeyAsync(string username, string requestKey)
    {
        await using MySqlConnection conn = await _db.OpenAsync();
        return await ReadByRequestKeyAsync(conn, username, requestKey);
    }

    public async Task<CreateAttemptResult> CreateAsync(
        Guid attemptId, string requestKey, Guid reservationId, string username)
    {
        await using MySqlConnection conn = await _db.OpenAsync();
        DateTime createdAt = Now();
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
            cmd.Parameters.AddWithValue("@createdAt", createdAt);
            await cmd.ExecuteNonQueryAsync();

            return new CreateAttemptResult(
                CreateAttemptResultCode.Created,
                new PaymentAttemptDto(attemptId, requestKey, reservationId, username, PaymentState.Pending, createdAt, null, null, null, null, null));
        }
        catch (MySqlException ex) when (ex.Number == 1062)
        {
            PaymentAttemptDto? existing = await ReadByRequestKeyAsync(conn, username, requestKey);
            if (existing is null)
                return new CreateAttemptResult(CreateAttemptResultCode.ConflictingRequest, null);

            return existing.ReservationId == reservationId
                ? new CreateAttemptResult(CreateAttemptResultCode.AlreadyExists, existing)
                : new CreateAttemptResult(CreateAttemptResultCode.ConflictingRequest, null);
        }
    }

    public async Task<PaymentAttemptDto?> GetByAttemptIdAsync(Guid attemptId)
    {
        await using MySqlConnection conn = await _db.OpenAsync();
        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.CommandText =
            SelectAttempt + "WHERE pa.AttemptId = @attemptId";
        cmd.Parameters.AddWithValue("@attemptId", attemptId.ToString());
        await using MySqlDataReader reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return null;
        return ReadAttempt(reader);
    }

    public async Task<IReadOnlyList<PaymentAttemptDto>> GetByReservationAsync(Guid reservationId, string username)
    {
        await using MySqlConnection conn = await _db.OpenAsync();
        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.CommandText =
            SelectAttempt + "WHERE pa.ReservationId = @reservationId AND pa.RequestingUsername = @username " +
            "ORDER BY pa.CreatedAt DESC";
        cmd.Parameters.AddWithValue("@reservationId", reservationId.ToString());
        cmd.Parameters.AddWithValue("@username", username);
        await using MySqlDataReader reader = await cmd.ExecuteReaderAsync();
        List<PaymentAttemptDto> results = new List<PaymentAttemptDto>();
        while (await reader.ReadAsync())
            results.Add(ReadAttempt(reader));
        return results;
    }

    public async Task<ProcessAttemptResult> ProcessAsync(
        Guid attemptId, PaymentState finalState, int? authorizedAmount, string? denialCode, PendingActionType? pendingAction)
    {
        await using MySqlConnection conn = await _db.OpenAsync();
        await using MySqlTransaction tx = await conn.BeginTransactionAsync();

        await using MySqlCommand lockCmd = conn.CreateCommand();
        lockCmd.Transaction = tx;
        lockCmd.CommandText =
            SelectAttempt + "WHERE pa.AttemptId = @attemptId FOR UPDATE";
        lockCmd.Parameters.AddWithValue("@attemptId", attemptId.ToString());
        await using MySqlDataReader lockReader = await lockCmd.ExecuteReaderAsync();
        if (!await lockReader.ReadAsync())
        {
            await tx.RollbackAsync();
            return new ProcessAttemptResult(ProcessAttemptResultCode.AttemptNotFound, null);
        }
        PaymentAttemptDto current = ReadAttempt(lockReader);
        await lockReader.CloseAsync();

        if (current.State != PaymentState.Pending)
        {
            await tx.RollbackAsync();
            return new ProcessAttemptResult(ProcessAttemptResultCode.AlreadyProcessed, current);
        }

        await using MySqlCommand updateCmd = conn.CreateCommand();
        updateCmd.Transaction = tx;
        updateCmd.CommandText =
            "UPDATE PaymentAttempts SET State = @state, AuthorizedAmount = @amount, DenialCode = @denialCode, " +
            "ProcessedAt = @processedAt WHERE AttemptId = @attemptId";
        DateTime processedAt = Now();
        updateCmd.Parameters.AddWithValue("@state", (int)finalState);
        updateCmd.Parameters.AddWithValue("@processedAt", processedAt);
        updateCmd.Parameters.AddWithValue("@amount", (object?)authorizedAmount ?? DBNull.Value);
        updateCmd.Parameters.AddWithValue("@denialCode", (object?)denialCode ?? DBNull.Value);
        updateCmd.Parameters.AddWithValue("@attemptId", attemptId.ToString());
        await updateCmd.ExecuteNonQueryAsync();

        if (pendingAction is not null)
        {
            await using MySqlCommand actionCmd = conn.CreateCommand();
            actionCmd.Transaction = tx;
            actionCmd.CommandText =
                "INSERT INTO PendingPaymentActions (Id, AttemptId, ActionType, CreatedAt) " +
                "VALUES (@id, @attemptId, @actionType, @createdAt)";
            actionCmd.Parameters.AddWithValue("@id", Guid.NewGuid().ToString());
            actionCmd.Parameters.AddWithValue("@attemptId", attemptId.ToString());
            actionCmd.Parameters.AddWithValue("@actionType", (int)pendingAction.Value);
            actionCmd.Parameters.AddWithValue("@createdAt", processedAt);
            await actionCmd.ExecuteNonQueryAsync();
        }

        await tx.CommitAsync();
        PaymentAttemptDto updated = current with
        {
            State = finalState, AuthorizedAmount = authorizedAmount, DenialCode = denialCode,
            ProcessedAt = processedAt, PendingAction = pendingAction
        };
        return new ProcessAttemptResult(ProcessAttemptResultCode.Processed, updated);
    }

    public async Task<IEnumerable<PaymentAttemptDto>> GetPendingWithChosenOutcomeAsync()
    {
        await using MySqlConnection conn = await _db.OpenAsync();
        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.CommandText =
            SelectAttempt + "WHERE pa.State = 0 AND pa.ChosenOutcome IS NOT NULL";
        await using MySqlDataReader reader = await cmd.ExecuteReaderAsync();
        List<PaymentAttemptDto> results = new List<PaymentAttemptDto>();
        while (await reader.ReadAsync())
            results.Add(ReadAttempt(reader));
        return results;
    }

    public async Task<IEnumerable<PendingReleaseDto>> GetPendingReleasesAsync()
    {
        await using MySqlConnection conn = await _db.OpenAsync();
        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.CommandText =
            "SELECT ppa.Id, ppa.AttemptId, pa.ReservationId " +
            "FROM PendingPaymentActions ppa " +
            "JOIN PaymentAttempts pa ON pa.AttemptId = ppa.AttemptId " +
            "WHERE ppa.ActionType = 1";
        await using MySqlDataReader reader = await cmd.ExecuteReaderAsync();
        List<PendingReleaseDto> results = new List<PendingReleaseDto>();
        while (await reader.ReadAsync())
            results.Add(new PendingReleaseDto(reader.GetGuid("Id"), reader.GetGuid("AttemptId"), reader.GetGuid("ReservationId")));
        return results;
    }

    public async Task DeletePendingActionAsync(Guid actionId)
    {
        await using MySqlConnection conn = await _db.OpenAsync();
        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM PendingPaymentActions WHERE Id = @id";
        cmd.Parameters.AddWithValue("@id", actionId.ToString());
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<IEnumerable<PendingWebhookDto>> GetPendingWebhooksAsync()
    {
        await using MySqlConnection conn = await _db.OpenAsync();
        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.CommandText =
            "SELECT ppa.Id, ppa.AttemptId, pa.ReservationId, pa.AuthorizedAmount, ppa.CreatedAt AS SoldAt, ppa.Attempts " +
            "FROM PendingPaymentActions ppa " +
            "JOIN PaymentAttempts pa ON pa.AttemptId = ppa.AttemptId " +
            "WHERE ppa.ActionType = 0 AND (ppa.NextAttemptAt IS NULL OR ppa.NextAttemptAt <= @now)";
        cmd.Parameters.AddWithValue("@now", Now());
        await using MySqlDataReader reader = await cmd.ExecuteReaderAsync();
        List<PendingWebhookDto> results = new List<PendingWebhookDto>();
        while (await reader.ReadAsync())
            results.Add(new PendingWebhookDto(
                reader.GetGuid("Id"),
                reader.GetGuid("AttemptId"),
                reader.GetGuid("ReservationId"),
                reader.GetInt32("AuthorizedAmount"),
                reader.GetDateTime("SoldAt"),
                reader.GetInt32("Attempts")));
        return results;
    }

    public async Task UpdateWebhookAttemptAsync(Guid actionId, DateTime nextAttemptAt)
    {
        await using MySqlConnection conn = await _db.OpenAsync();
        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.CommandText =
            "UPDATE PendingPaymentActions SET Attempts = Attempts + 1, NextAttemptAt = @nextAttemptAt WHERE Id = @id";
        cmd.Parameters.AddWithValue("@nextAttemptAt", nextAttemptAt);
        cmd.Parameters.AddWithValue("@id", actionId.ToString());
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task MarkAsSoldAndDeletePendingActionAsync(Guid attemptId, Guid actionId)
    {
        await using MySqlConnection conn = await _db.OpenAsync();
        await using MySqlTransaction tx = await conn.BeginTransactionAsync();

        await using MySqlCommand updateCmd = conn.CreateCommand();
        updateCmd.Transaction = tx;
        updateCmd.CommandText =
            "UPDATE PaymentAttempts SET State = 3 WHERE AttemptId = @attemptId AND State = 1";
        updateCmd.Parameters.AddWithValue("@attemptId", attemptId.ToString());
        await updateCmd.ExecuteNonQueryAsync();

        await using MySqlCommand deleteCmd = conn.CreateCommand();
        deleteCmd.Transaction = tx;
        deleteCmd.CommandText = "DELETE FROM PendingPaymentActions WHERE Id = @id";
        deleteCmd.Parameters.AddWithValue("@id", actionId.ToString());
        await deleteCmd.ExecuteNonQueryAsync();

        await tx.CommitAsync();
    }

    private static async Task<PaymentAttemptDto?> ReadByRequestKeyAsync(MySqlConnection conn, string username, string requestKey)
    {
        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.CommandText =
            SelectAttempt + "WHERE pa.RequestingUsername = @username AND pa.RequestKey = @requestKey";
        cmd.Parameters.AddWithValue("@username", username);
        cmd.Parameters.AddWithValue("@requestKey", requestKey);
        await using MySqlDataReader reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return null;
        return ReadAttempt(reader);
    }

    public async Task<ChosenOutcome?> CommitChosenOutcomeAsync(Guid attemptId, ChosenOutcome outcome)
    {
        await using MySqlConnection conn = await _db.OpenAsync();

        await using MySqlCommand updateCmd = conn.CreateCommand();
        updateCmd.CommandText =
            "UPDATE PaymentAttempts SET ChosenOutcome = @outcome " +
            "WHERE AttemptId = @attemptId AND State = 0 AND ChosenOutcome IS NULL";
        updateCmd.Parameters.AddWithValue("@outcome", (int)outcome);
        updateCmd.Parameters.AddWithValue("@attemptId", attemptId.ToString());
        await updateCmd.ExecuteNonQueryAsync();

        await using MySqlCommand readCmd = conn.CreateCommand();
        readCmd.CommandText =
            "SELECT ChosenOutcome FROM PaymentAttempts WHERE AttemptId = @attemptId AND State = 0";
        readCmd.Parameters.AddWithValue("@attemptId", attemptId.ToString());
        object? value = await readCmd.ExecuteScalarAsync();
        return value is null or DBNull ? null : (ChosenOutcome)Convert.ToInt32(value);
    }

    // DATETIME columns store whole seconds; truncating here keeps responses equal to what is read back.
    private static DateTime Now()
    {
        DateTime now = DateTime.Now;
        return new DateTime(now.Ticks - now.Ticks % TimeSpan.TicksPerSecond);
    }

    private static PaymentAttemptDto ReadAttempt(MySqlDataReader reader) =>
        new PaymentAttemptDto(
            reader.GetGuid("AttemptId"),
            reader.GetString("RequestKey"),
            reader.GetGuid("ReservationId"),
            reader.GetString("RequestingUsername"),
            (PaymentState)reader.GetByte("State"),
            reader.GetDateTime("CreatedAt"),
            reader.IsDBNull(reader.GetOrdinal("AuthorizedAmount")) ? null : reader.GetInt32("AuthorizedAmount"),
            reader.IsDBNull(reader.GetOrdinal("ChosenOutcome")) ? null : (ChosenOutcome)reader.GetByte("ChosenOutcome"),
            reader.IsDBNull(reader.GetOrdinal("DenialCode")) ? null : reader.GetString("DenialCode"),
            reader.IsDBNull(reader.GetOrdinal("ProcessedAt")) ? null : reader.GetDateTime("ProcessedAt"),
            reader.IsDBNull(reader.GetOrdinal("PendingAction")) ? null : (PendingActionType)reader.GetByte("PendingAction"));
}
