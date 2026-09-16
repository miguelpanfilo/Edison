using Edison.Common.Models;

namespace Edison.Server.Persistence.Interfaces;

public interface IVehiculoRepository
{
    bool TryAdd(VehiculoDto vehicle);

    bool TryUpdate(string modelName, Action<VehiculoDto> update);

    VehiculoDto? GetByName(string modelName);
}
