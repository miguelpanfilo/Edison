using Edison.Common.Models;
using Edison.Common.Protocol;

namespace Edison.Server.Services.Interfaces;

public interface IVehicleService
{
    StatusCode Add(VehicleDto vehicle, string creatorUsername);

    StatusCode CanUploadImage(string modelName, string username);

    StatusCode SetImage(string modelName, string imagePath, out string? previousImagePath);

    StatusCode Update(string modelName, VehicleDto newData, string requestingUsername);

    StatusCode Delete(string modelName, string requestingUsername);

    VehicleDto? GetDetail(string modelName);

    IReadOnlyList<VehicleDto> Filter(VehicleFilter criteria);
}
