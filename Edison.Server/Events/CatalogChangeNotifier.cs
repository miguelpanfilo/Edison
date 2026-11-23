using Edison.Common.Models;
using Edison.Server.Persistence.Interfaces;

namespace Edison.Server.Events;

public record CatalogChange(string ModelName, int Price, int Available, bool IsActive, long Version);

public class CatalogChangeNotifier
{
    private readonly IVehicleRepository _vehicleRepository;

    public event Action<CatalogChange>? Changed;

    public CatalogChangeNotifier(IVehicleRepository vehicleRepository)
    {
        _vehicleRepository = vehicleRepository;
    }

    public async Task NotifyAsync(string modelName)
    {
        try
        {
            VehicleDto? vehicle = await _vehicleRepository.GetByNameAsync(modelName);
            if (vehicle == null)
                return;

            Changed?.Invoke(new CatalogChange(vehicle.ModelName, vehicle.Price,
                vehicle.Stock - vehicle.ReservedUnits, vehicle.IsActive, vehicle.Version));
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Error al notificar el cambio de catálogo de {modelName}: {ex.Message}");
        }
    }
}
