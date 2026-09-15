using Edison.Common.Models;

namespace Edison.Server.Persistence.Interfaces;

public interface IVehiculoRepository
{
    /// <summary>Agrega el vehículo solo si no existe otro con el mismo nombre. La verificación y el alta son atómicas.</summary>
    bool TryAdd(VehiculoDto vehiculo);

    /// <summary>Aplica una modificación sobre el vehículo bajo exclusión mutua. Devuelve false si no existe.</summary>
    bool TryUpdate(string nombreModelo, Action<VehiculoDto> actualizar);

    /// <summary>Devuelve una copia del vehículo, o null si no existe.</summary>
    VehiculoDto? GetByNombre(string nombreModelo);

    bool Exists(string nombreModelo);
}
