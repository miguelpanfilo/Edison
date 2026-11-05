using Edison.Common.Models;

namespace Edison.Common.Events;

public class ReservationEventPayload
{
    public required Guid ReservationId { get; set; }
    public required string VehicleModelName { get; set; }
    public required string RequestingUsername { get; set; }
    public required DateTimeOffset CreationDate { get; set; }
    public required ReservationState State { get; set; }
    public required ReservationState? PreviousState { get; set; }
    public required int? ReservedPrice { get; set; }
    public required DateTimeOffset LastUpdateDate { get; set; }
    public required Guid? SaleId { get; set; }
}
