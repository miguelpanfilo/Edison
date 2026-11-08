namespace Edison.Server.Persistence;

public class OutboxMessage
{
    public long Id { get; set; }
    public Guid EventId { get; set; }
    public string Exchange { get; set; } = string.Empty;
    public string EventType { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public int Attempts { get; set; }
}
