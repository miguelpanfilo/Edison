using System.Text;
using Edison.Common.Events;
using Edison.Server.Persistence.Interfaces;
using MySqlConnector;

namespace Edison.Server.Persistence;

public class OutboxRepository : IOutboxRepository
{
    private const int Pending = 0;
    private const int Sent = 1;
    private const int MaxErrorLength = 500;

    private readonly DatabaseConnection _db;

    public OutboxRepository(DatabaseConnection db)
    {
        _db = db;
    }

    // Uses the caller's connection and transaction so the event is saved or discarded together with the business change.
    public async Task AddAsync<TPayload>(MySqlConnection connection, MySqlTransaction transaction, string exchange, EventMessage<TPayload> message)
    {
        byte[] body = EventCodec.Serialize(message);

        await using MySqlCommand cmd = connection.CreateCommand();
        cmd.Transaction = transaction;
        cmd.CommandText =
            "INSERT INTO Outbox (EventId, Exchange, EventType, Payload, State, CreatedAt) " +
            "VALUES (@eventId, @exchange, @eventType, @payload, @state, @createdAt)";
        cmd.Parameters.AddWithValue("@eventId", message.EventId.ToString());
        cmd.Parameters.AddWithValue("@exchange", exchange);
        cmd.Parameters.AddWithValue("@eventType", message.EventType);
        cmd.Parameters.AddWithValue("@payload", Encoding.UTF8.GetString(body));
        cmd.Parameters.AddWithValue("@state", Pending);
        cmd.Parameters.AddWithValue("@createdAt", DateTime.Now);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<IReadOnlyList<OutboxMessage>> GetPendingAsync(int limit)
    {
        await using MySqlConnection conn = await _db.OpenAsync();
        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.CommandText =
            "SELECT Id, EventId, Exchange, EventType, Payload, Attempts " +
            "FROM Outbox WHERE State = @state AND (NextAttemptAt IS NULL OR NextAttemptAt <= @now) " +
            "ORDER BY Id LIMIT @limit";
        cmd.Parameters.AddWithValue("@state", Pending);
        cmd.Parameters.AddWithValue("@now", DateTime.Now);
        cmd.Parameters.AddWithValue("@limit", limit);
        await using MySqlDataReader reader = await cmd.ExecuteReaderAsync();
        var result = new List<OutboxMessage>();
        while (await reader.ReadAsync())
        {
            result.Add(new OutboxMessage
            {
                Id = reader.GetInt64("Id"),
                EventId = reader.GetGuid("EventId"),
                Exchange = reader.GetString("Exchange"),
                EventType = reader.GetString("EventType"),
                Payload = reader.GetString("Payload"),
                Attempts = reader.GetInt32("Attempts")
            });
        }
        return result.AsReadOnly();
    }

    public async Task<bool> MarkSentAsync(long id, DateTime sentAt)
    {
        await using MySqlConnection conn = await _db.OpenAsync();
        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.CommandText =
            "UPDATE Outbox SET State = @sent, SentAt = @sentAt, LastError = NULL " +
            "WHERE Id = @id AND State = @pending";
        cmd.Parameters.AddWithValue("@id", id);
        cmd.Parameters.AddWithValue("@sent", Sent);
        cmd.Parameters.AddWithValue("@pending", Pending);
        cmd.Parameters.AddWithValue("@sentAt", sentAt);
        return await cmd.ExecuteNonQueryAsync() == 1;
    }

    public async Task RecordFailureAsync(long id, string error, DateTime nextAttemptAt)
    {
        await using MySqlConnection conn = await _db.OpenAsync();
        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.CommandText =
            "UPDATE Outbox SET Attempts = Attempts + 1, LastError = @error, NextAttemptAt = @nextAttemptAt " +
            "WHERE Id = @id AND State = @pending";
        cmd.Parameters.AddWithValue("@id", id);
        cmd.Parameters.AddWithValue("@pending", Pending);
        cmd.Parameters.AddWithValue("@error", error.Length > MaxErrorLength ? error[..MaxErrorLength] : error);
        cmd.Parameters.AddWithValue("@nextAttemptAt", nextAttemptAt);
        await cmd.ExecuteNonQueryAsync();
    }
}
