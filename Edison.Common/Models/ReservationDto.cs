namespace Edison.Common.Models;

public class ReservationDto
{
    public Guid Id { get; set; }
    public string VehicleModelName { get; set; } = string.Empty;
    public string RequestingUsername { get; set; } = string.Empty;
    public DateTime CreationDate { get; set; }
    public ReservationState State { get; set; }
    public DateTime LastUpdateDate { get; set; }
    public int? ReservedPrice { get; set; }
}
