namespace Edison.Common.Models;

public class VehicleDto
{
    public string ModelName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int Price { get; set; }
    public DateTime PromisedDeliveryDate { get; set; }
    public int Stock { get; set; }
    public int ReservedUnits { get; set; }
    public string? ImagePath { get; set; }
    public string CreatorUsername { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public long Version { get; set; }
}
