using Edison.Common.Events;
using MySqlConnector;

namespace Edison.Server.Persistence.Interfaces;

public interface IOutboxRepository
{
    Task AddAsync<TPayload>(MySqlConnection connection, MySqlTransaction transaction, string exchange, EventMessage<TPayload> message);
    Task<IReadOnlyList<OutboxMessage>> GetPendingAsync(int limit);
    Task<bool> MarkSentAsync(long id, DateTime sentAt);
    Task RecordFailureAsync(long id, string error, DateTime nextAttemptAt);
}
