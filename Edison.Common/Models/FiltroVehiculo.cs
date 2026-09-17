namespace Edison.Common.Models;

public class FiltroVehiculo
{
    public string Nombre { get; set; } = string.Empty;
    public int PrecioMinimo { get; set; }
    public int PrecioMaximo { get; set; }
    public bool SoloDisponibles { get; set; }
}
