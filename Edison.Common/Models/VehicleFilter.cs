namespace Edison.Common.Models;

public class VehicleFilter
{
    public string ModelName { get; set; } = string.Empty;
    public int MinPrice { get; set; }
    public int MaxPrice { get; set; }
    public bool OnlyAvailable { get; set; }
}
