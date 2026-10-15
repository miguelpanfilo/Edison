using Edison.Common.Models;
using Edison.Common.Protocol;
using Edison.Server.Persistence.Interfaces;
using Edison.Server.Services.Interfaces;
using Edison.Server.Storage.Interfaces;

namespace Edison.Server.Services;

public class VehicleService : IVehicleService
{
    private readonly IVehicleRepository _vehicleRepository;
    private readonly IImageStorage _imageStorage;

    public VehicleService(IVehicleRepository vehicleRepository, IImageStorage imageStorage)
    {
        _vehicleRepository = vehicleRepository;
        _imageStorage = imageStorage;
    }

    public StatusCode Add(VehicleDto vehicle, string creatorUsername)
    {
        if (string.IsNullOrWhiteSpace(vehicle.ModelName) || vehicle.Price <= 0 || vehicle.Stock < 0)
            return StatusCode.InvalidData;

        vehicle.CreatorUsername = creatorUsername;
        vehicle.ReservedUnits = 0;
        vehicle.ImagePath = null;

        return _vehicleRepository.TryAdd(vehicle)
            ? StatusCode.Ok
            : StatusCode.VehicleAlreadyExists;
    }

    public StatusCode CanUploadImage(string modelName, string username)
    {
        VehicleDto? vehicle = _vehicleRepository.GetByName(modelName);
        if (vehicle == null)
            return StatusCode.NotFound;

        if (vehicle.CreatorUsername != username)
            return StatusCode.OperationNotAllowed;

        return StatusCode.Ok;
    }

    public StatusCode SetImage(string modelName, string imagePath, out string? previousImagePath)
    {
        string? previous = null;
        bool updated = _vehicleRepository.TryUpdate(modelName, v =>
        {
            previous = v.ImagePath;
            v.ImagePath = imagePath;
        });

        previousImagePath = previous;
        return updated ? StatusCode.Ok : StatusCode.NotFound;
    }

    public StatusCode Update(string modelName, VehicleDto newData, string requestingUsername)
    {
        StatusCode status = StatusCode.Ok;
        bool found = _vehicleRepository.TryUpdate(modelName, v =>
        {
            if (v.CreatorUsername != requestingUsername)
            {
                status = StatusCode.OperationNotAllowed;
                return;
            }

            if (v.Stock - v.ReservedUnits <= 0)
            {
                status = StatusCode.OperationNotAllowed;
                return;
            }

            if (newData.Stock < v.ReservedUnits)
            {
                status = StatusCode.InvalidData;
                return;
            }

            v.Description = newData.Description;
            v.Price = newData.Price;
            v.PromisedDeliveryDate = newData.PromisedDeliveryDate;
            v.Stock = newData.Stock;
        });

        return found ? status : StatusCode.NotFound;
    }

    public VehicleDto? GetDetail(string modelName)
    {
        return _vehicleRepository.GetByName(modelName);
    }

    public IReadOnlyList<VehicleDto> Filter(VehicleFilter criteria)
    {
        IEnumerable<VehicleDto> query = _vehicleRepository.GetAll();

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

    public StatusCode Delete(string modelName, string requestingUsername)
    {
        if (string.IsNullOrWhiteSpace(modelName))
            return StatusCode.InvalidData;

        VehicleDto? vehicle = _vehicleRepository.GetByName(modelName);
        if (vehicle == null)
            return StatusCode.NotFound;

        if (vehicle.CreatorUsername != requestingUsername || vehicle.ReservedUnits > 0)
            return StatusCode.OperationNotAllowed;

        bool removed = _vehicleRepository.TryRemove(
            modelName,
            current => current.CreatorUsername == requestingUsername && current.ReservedUnits == 0,
            out VehicleDto? removedVehicle);

        if (!removed)
            return _vehicleRepository.GetByName(modelName) == null
                ? StatusCode.NotFound
                : StatusCode.OperationNotAllowed;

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
