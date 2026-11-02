namespace Edison.Common.Events;

public class EventMessage<TPayload>
{
    public required Guid EventId { get; set; }
    public required string EventType { get; set; }
    public required int ContractVersion { get; set; }
    public required DateTimeOffset OccurredAt { get; set; }
    public required long EntityVersion { get; set; }
    public required TPayload Payload { get; set; }
}
