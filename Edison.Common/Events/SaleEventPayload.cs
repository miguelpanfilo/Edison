using Edison.Common.Models;

namespace Edison.Common.Events;

public class SaleEventPayload
{
    public required Guid SaleId { get; set; }
    public required Guid PaymentId { get; set; }
    public required Guid ReservationId { get; set; }
    public required long ReservationVersion { get; set; }
    public required ReservationState ReservationState { get; set; }
    public required string VehicleModelName { get; set; }
    public required string VehicleDescription { get; set; }
    public required string BuyerUsername { get; set; }
    public required int Amount { get; set; }
    public required DateTimeOffset SoldAt { get; set; }
}
