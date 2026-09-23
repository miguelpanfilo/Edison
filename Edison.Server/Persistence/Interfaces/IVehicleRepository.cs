using Edison.Common.Models;

namespace Edison.Server.Persistence.Interfaces;

public interface IVehicleRepository
{
    bool TryAdd(VehicleDto vehicle);

    bool TryUpdate(string modelName, Action<VehicleDto> update);

    bool TryRemove(string modelName, Func<VehicleDto, bool> predicate, out VehicleDto? removedVehicle);

    VehicleDto? GetByName(string modelName);

    bool TryReserveUnit(string modelName);

    bool TryReleaseUnit(string modelName);

    IReadOnlyList<VehicleDto> GetAll();
}
