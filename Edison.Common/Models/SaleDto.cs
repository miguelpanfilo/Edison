namespace Edison.Common.Models;

public class SaleDto
{
    public Guid Id { get; set; }
    public Guid PaymentId { get; set; }
    public Guid ReservationId { get; set; }
    public string VehicleModelName { get; set; } = string.Empty;
    public string VehicleDescription { get; set; } = string.Empty;
    public string BuyerUsername { get; set; } = string.Empty;
    public int Amount { get; set; }
    public DateTime SoldAt { get; set; }
}
