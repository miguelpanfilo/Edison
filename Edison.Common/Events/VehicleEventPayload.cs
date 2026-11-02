namespace Edison.Common.Events;

public class VehicleEventPayload
{
    public required string ModelName { get; set; }
    public required int Price { get; set; }
    public required int Stock { get; set; }
    public required int ReservedUnits { get; set; }
    public required bool IsActive { get; set; }
}
