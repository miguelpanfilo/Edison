using Edison.Common.Models;

namespace Edison.Server.Persistence.Interfaces;

public interface IVehicleRepository
{
    Task<bool> TryAddAsync(VehicleDto vehicle);

    Task<bool> TryReactivateAsync(VehicleDto vehicle);

    Task<bool> TryUpdateAsync(string modelName, Action<VehicleDto> update, bool validateStock = false);

    Task<(bool Removed, VehicleDto? Vehicle)> TryRemoveAsync(string modelName, Func<VehicleDto, bool> predicate);

    Task<VehicleDto?> GetByNameAsync(string modelName);

    Task<IReadOnlyList<VehicleDto>> GetAllAsync();
}
