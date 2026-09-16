using Edison.Common.Models;

namespace Edison.Server.Persistence.Interfaces;

public interface IVehicleRepository
{
    bool TryAdd(VehicleDto vehicle);

    bool TryUpdate(string modelName, Action<VehicleDto> update);

    VehicleDto? GetByName(string modelName);
}
