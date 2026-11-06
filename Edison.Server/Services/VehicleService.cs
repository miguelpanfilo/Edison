using Edison.Common.Models;
using Edison.Common.Protocol;
using Edison.Server.Events;
using Edison.Server.Persistence.Interfaces;
using Edison.Server.Services.Interfaces;
using Edison.Server.Storage.Interfaces;

namespace Edison.Server.Services;

public class VehicleService : IVehicleService
{
    private readonly IVehicleRepository _vehicleRepository;
    private readonly IImageStorage _imageStorage;
    private readonly CatalogChangeNotifier _catalogNotifier;

    public VehicleService(IVehicleRepository vehicleRepository, IImageStorage imageStorage,
        CatalogChangeNotifier catalogNotifier)
    {
        _vehicleRepository = vehicleRepository;
        _imageStorage = imageStorage;
        _catalogNotifier = catalogNotifier;
    }

    public async Task<StatusCode> AddAsync(VehicleDto vehicle, string creatorUsername)
    {
        if (string.IsNullOrWhiteSpace(vehicle.ModelName) || vehicle.Price <= 0 || vehicle.Stock < 0)
            return StatusCode.InvalidData;

        vehicle.CreatorUsername = creatorUsername;
        vehicle.ReservedUnits = 0;
        vehicle.ImagePath = null;
        vehicle.IsActive = true;

        if (await _vehicleRepository.TryAddAsync(vehicle))
        {
            await _catalogNotifier.NotifyAsync(vehicle.ModelName);
            return StatusCode.Ok;
        }

        VehicleDto? existing = await _vehicleRepository.GetByNameAsync(vehicle.ModelName);
        if (existing == null || existing.IsActive)
            return StatusCode.VehicleAlreadyExists;
        if (existing.CreatorUsername != creatorUsername)
            return StatusCode.OperationNotAllowed;

        vehicle.ModelName = existing.ModelName;
        if (!await _vehicleRepository.TryReactivateAsync(vehicle))
            return StatusCode.VehicleAlreadyExists;

        await _catalogNotifier.NotifyAsync(vehicle.ModelName);
        return StatusCode.Ok;
    }

    public async Task<StatusCode> CanUploadImageAsync(string modelName, string username)
    {
        VehicleDto? vehicle = await _vehicleRepository.GetByNameAsync(modelName);
        if (vehicle == null || !vehicle.IsActive)
            return StatusCode.NotFound;

        if (vehicle.CreatorUsername != username)
            return StatusCode.OperationNotAllowed;

        if (vehicle.Stock - vehicle.ReservedUnits <= 0)
            return StatusCode.NoStock;

        return StatusCode.Ok;
    }

    public async Task<(StatusCode Status, string? PreviousImagePath)> SetImageAsync(string modelName, string imagePath)
    {
        string? previous = null;
        bool updated = await _vehicleRepository.TryUpdateAsync(modelName, v =>
        {
            previous = v.ImagePath;
            v.ImagePath = imagePath;
            return true;
        });
        return (updated ? StatusCode.Ok : StatusCode.NotFound, previous);
    }

    public async Task<StatusCode> UpdateAsync(string modelName, VehicleDto newData, string requestingUsername)
    {
        StatusCode status = StatusCode.Ok;
        bool updated = await _vehicleRepository.TryUpdateAsync(modelName, v =>
        {
            if (v.CreatorUsername != requestingUsername)
            {
                status = StatusCode.OperationNotAllowed;
                return false;
            }

            if (v.Stock - v.ReservedUnits <= 0)
            {
                status = StatusCode.NoStock;
                return false;
            }

            if (newData.Stock <= v.ReservedUnits)
            {
                status = StatusCode.InvalidData;
                return false;
            }

            v.Description = newData.Description;
            v.Price = newData.Price;
            v.PromisedDeliveryDate = newData.PromisedDeliveryDate;
            v.Stock = newData.Stock;
            return true;
        }, validateStock: true, publishEvent: true);

        if (status != StatusCode.Ok)
            return status;
        if (updated)
        {
            await _catalogNotifier.NotifyAsync(modelName);
            return StatusCode.Ok;
        }

        // A reservation can change stock after the callback validated it.
        // The SQL condition rejects that write; this read only selects the response.
        VehicleDto? current = await _vehicleRepository.GetByNameAsync(modelName);
        if (current == null || !current.IsActive)
            return StatusCode.NotFound;
        if (current.Stock - current.ReservedUnits <= 0)
            return StatusCode.NoStock;
        if (newData.Stock <= current.ReservedUnits)
            return StatusCode.InvalidData;
        return StatusCode.OperationNotAllowed;
    }

    public async Task<VehicleDto?> GetDetailAsync(string modelName)
    {
        VehicleDto? vehicle = await _vehicleRepository.GetByNameAsync(modelName);
        return vehicle?.IsActive == true ? vehicle : null;
    }

    public async Task<IReadOnlyList<VehicleDto>> FilterAsync(VehicleFilter criteria)
    {
        IEnumerable<VehicleDto> query = (await _vehicleRepository.GetAllAsync()).Where(v => v.IsActive);

        if (!string.IsNullOrWhiteSpace(criteria.ModelName))
            query = query.Where(v => v.ModelName.Contains(criteria.ModelName, StringComparison.OrdinalIgnoreCase));

        if (criteria.MinPrice > 0)
            query = query.Where(v => v.Price >= criteria.MinPrice);

        if (criteria.MaxPrice > 0)
            query = query.Where(v => v.Price <= criteria.MaxPrice);

        if (criteria.OnlyAvailable)
            query = query.Where(v => v.Stock - v.ReservedUnits > 0);

        return query.ToList().AsReadOnly();
    }

    public async Task<StatusCode> DeleteAsync(string modelName, string requestingUsername)
    {
        if (string.IsNullOrWhiteSpace(modelName))
            return StatusCode.InvalidData;

        VehicleDto? vehicle = await _vehicleRepository.GetByNameAsync(modelName);
        if (vehicle == null || !vehicle.IsActive)
            return StatusCode.NotFound;

        if (vehicle.CreatorUsername != requestingUsername || vehicle.ReservedUnits > 0)
            return StatusCode.OperationNotAllowed;

        var (removed, removedVehicle) = await _vehicleRepository.TryRemoveAsync(modelName, current => current.CreatorUsername == requestingUsername && current.ReservedUnits == 0);

        if (!removed)
            return await _vehicleRepository.GetByNameAsync(modelName) == null ? StatusCode.NotFound : StatusCode.OperationNotAllowed;

        await _catalogNotifier.NotifyAsync(modelName);

        if (removedVehicle?.ImagePath == null)
            return StatusCode.Ok;

        try
        {
            _imageStorage.Delete(removedVehicle.ImagePath);
            return StatusCode.Ok;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return StatusCode.InternalError;
        }
    }
}
