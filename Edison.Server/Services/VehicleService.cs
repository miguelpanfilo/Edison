using Edison.Common.Models;
using Edison.Common.Protocol;
using Edison.Server.Persistence.Interfaces;
using Edison.Server.Services.Interfaces;

namespace Edison.Server.Services;

public class VehicleService : IVehicleService
{
    private readonly IVehicleRepository _vehicleRepository;

    public VehicleService(IVehicleRepository vehicleRepository)
    {
        _vehicleRepository = vehicleRepository;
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
        VehicleDto? vehicle = _vehicleRepository.GetByName(modelName);
        if (vehicle == null)
            return StatusCode.NotFound;

        if (vehicle.CreatorUsername != requestingUsername)
            return StatusCode.OperationNotAllowed;

        if (newData.Stock < vehicle.ReservedUnits)
            return StatusCode.InvalidData;

        _vehicleRepository.TryUpdate(modelName, v =>
        {
            v.Description = newData.Description;
            v.Price = newData.Price;
            v.PromisedDeliveryDate = newData.PromisedDeliveryDate;
            v.Stock = newData.Stock;
        });

        return StatusCode.Ok;
    }
}
