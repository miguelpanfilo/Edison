using Edison.Common.Models;

namespace Edison.Server.Persistence.Interfaces;

public interface IVehiculoRepository
{
    bool TryAdd(VehiculoDto vehiculo);

    bool TryUpdate(string nombreModelo, Action<VehiculoDto> actualizar);

    VehiculoDto? GetByNombre(string nombreModelo);

    IReadOnlyList<VehiculoDto> GetAll();
}
