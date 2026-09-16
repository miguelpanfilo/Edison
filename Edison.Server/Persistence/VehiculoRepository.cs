using Edison.Common.Models;
using Edison.Server.Persistence.Interfaces;

namespace Edison.Server.Persistence;

public class VehiculoRepository : IVehiculoRepository
{
    private readonly Dictionary<string, VehiculoDto> _vehicles = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _lock = new();

    public bool TryAdd(VehiculoDto vehicle)
    {
        lock (_lock)
        {
            if (_vehicles.ContainsKey(vehicle.NombreModelo))
                return false;

            _vehicles[vehicle.NombreModelo] = Copy(vehicle);
            return true;
        }
    }

    public bool TryUpdate(string modelName, Action<VehiculoDto> update)
    {
        lock (_lock)
        {
            if (!_vehicles.TryGetValue(modelName, out var vehicle))
                return false;

            update(vehicle);
            return true;
        }
    }

    public VehiculoDto? GetByName(string modelName)
    {
        lock (_lock)
            return _vehicles.TryGetValue(modelName, out var vehicle) ? Copy(vehicle) : null;
    }

    private static VehiculoDto Copy(VehiculoDto original)
    {
        return new VehiculoDto
        {
            NombreModelo = original.NombreModelo,
            Descripcion = original.Descripcion,
            Precio = original.Precio,
            FechaEntregaPrometida = original.FechaEntregaPrometida,
            Stock = original.Stock,
            UnidadesReservadas = original.UnidadesReservadas,
            RutaImagen = original.RutaImagen,
            UsuarioCreador = original.UsuarioCreador
        };
    }
}
