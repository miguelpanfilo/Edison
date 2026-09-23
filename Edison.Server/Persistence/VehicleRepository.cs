using Edison.Common.Models;
using Edison.Server.Persistence.Interfaces;

namespace Edison.Server.Persistence;

public class VehicleRepository : IVehicleRepository
{
    private readonly Dictionary<string, VehicleDto> _vehicles = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _lock = new();

    public bool TryAdd(VehicleDto vehicle)
    {
        lock (_lock)
        {
            if (_vehicles.ContainsKey(vehicle.ModelName))
                return false;

            _vehicles[vehicle.ModelName] = Copy(vehicle);
            return true;
        }
    }

    public bool TryUpdate(string modelName, Action<VehicleDto> update)
    {
        lock (_lock)
        {
            if (!_vehicles.TryGetValue(modelName, out var vehicle))
                return false;

            update(vehicle);
            return true;
        }
    }

    public bool TryRemove(string modelName, Func<VehicleDto, bool> predicate, out VehicleDto? removedVehicle)
    {
        lock (_lock)
        {
            if (!_vehicles.TryGetValue(modelName, out var vehicle) || !predicate(vehicle))
            {
                removedVehicle = null;
                return false;
            }

            removedVehicle = Copy(vehicle);
            _vehicles.Remove(modelName);
            return true;
        }
    }

    public VehicleDto? GetByName(string modelName)
    {
        lock (_lock)
            return _vehicles.TryGetValue(modelName, out var vehicle) ? Copy(vehicle) : null;
    }

    public bool TryReserveUnit(string modelName)
    {
        lock (_lock)
        {
            if (!_vehicles.TryGetValue(modelName, out var vehicle))
                return false;

            if (vehicle.Stock - vehicle.ReservedUnits <= 0)
                return false;

            vehicle.ReservedUnits++;
            return true;
        }
    }

    public bool TryReleaseUnit(string modelName)
    {
        lock (_lock)
        {
            if (!_vehicles.TryGetValue(modelName, out VehicleDto? vehicle) || vehicle.ReservedUnits <= 0)
                return false;

            vehicle.ReservedUnits--;
            return true;
        }
    }

    public IReadOnlyList<VehicleDto> GetAll()
    {
        lock (_lock)
            return _vehicles.Values.Select(Copy).ToList().AsReadOnly();
    }

    private static VehicleDto Copy(VehicleDto original)
    {
        return new VehicleDto
        {
            ModelName = original.ModelName,
            Description = original.Description,
            Price = original.Price,
            PromisedDeliveryDate = original.PromisedDeliveryDate,
            Stock = original.Stock,
            ReservedUnits = original.ReservedUnits,
            ImagePath = original.ImagePath,
            CreatorUsername = original.CreatorUsername
        };
    }
}
