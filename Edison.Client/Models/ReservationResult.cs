using Edison.Common.Protocol;

namespace Edison.Client.Models;

public class ReservationResult
{
    public StatusCode Status { get; set; }
    public Guid? ReservationId { get; set; }
}
