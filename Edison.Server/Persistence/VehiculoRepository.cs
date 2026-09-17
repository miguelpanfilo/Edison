using Edison.Common.Models;
using Edison.Server.Persistence.Interfaces;

namespace Edison.Server.Persistence;

public class VehiculoRepository : IVehiculoRepository
{
    private readonly Dictionary<string, VehiculoDto> _vehiculos = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _lock = new();

    public bool TryAdd(VehiculoDto vehiculo)
    {
        lock (_lock)
        {
            if (_vehiculos.ContainsKey(vehiculo.NombreModelo))
                return false;

            _vehiculos[vehiculo.NombreModelo] = Copiar(vehiculo);
            return true;
        }
    }

    public bool TryUpdate(string nombreModelo, Action<VehiculoDto> actualizar)
    {
        lock (_lock)
        {
            if (!_vehiculos.TryGetValue(nombreModelo, out var vehiculo))
                return false;

            actualizar(vehiculo);
            return true;
        }
    }

    public VehiculoDto? GetByNombre(string nombreModelo)
    {
        lock (_lock)
            return _vehiculos.TryGetValue(nombreModelo, out var vehiculo) ? Copiar(vehiculo) : null;
    }

    public IReadOnlyList<VehiculoDto> GetAll()
    {
        lock (_lock)
            return _vehiculos.Values.Select(Copiar).ToList();
    }

    private static VehiculoDto Copiar(VehiculoDto original)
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
