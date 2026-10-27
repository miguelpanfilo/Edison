using Edison.Common.Models;

namespace Edison.Server.Persistence.Interfaces;

public interface IVehicleRepository
{
    Task<bool> TryAddAsync(VehicleDto vehicle);

    Task<bool> TryUpdateAsync(string modelName, Action<VehicleDto> update);

    Task<(bool Removed, VehicleDto? Vehicle)> TryRemoveAsync(string modelName, Func<VehicleDto, bool> predicate);

    Task<VehicleDto?> GetByNameAsync(string modelName);

    Task<bool> TryReserveUnitAsync(string modelName);

    Task<bool> TryReleaseUnitAsync(string modelName);

    Task<IReadOnlyList<VehicleDto>> GetAllAsync();
}
