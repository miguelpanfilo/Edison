using Edison.Common.Models;
using Edison.Server.Persistence.Interfaces;

namespace Edison.Server.Persistence;

public class VehiculoRepository : IVehiculoRepository
{
    private readonly Dictionary<string, VehiculoDto> _vehiculos = new();
    private readonly object _lock = new();

    public bool TryAdd(VehiculoDto vehiculo)
    {
        // Verificar y agregar bajo el mismo lock: si fueran dos llamadas separadas (Exists + Add),
        // dos hilos podrían pasar la verificación a la vez y romper la unicidad del nombre.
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

    public bool Exists(string nombreModelo)
    {
        lock (_lock)
            return _vehiculos.ContainsKey(nombreModelo);
    }

    // Se guardan y devuelven copias para que ningún hilo modifique el objeto compartido fuera del lock.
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
