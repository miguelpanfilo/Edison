using Edison.Common.Models;
using Edison.Common.Protocol;

namespace Edison.Server.Services.Interfaces;

public interface IVehicleService
{
    Task<StatusCode> AddAsync(VehicleDto vehicle, string creatorUsername);
    Task<StatusCode> CanUploadImageAsync(string modelName, string username);
    Task<(StatusCode Status, string? PreviousImagePath)> SetImageAsync(string modelName, string imagePath);
    Task<StatusCode> UpdateAsync(string modelName, VehicleDto newData, string requestingUsername);
    Task<StatusCode> DeleteAsync(string modelName, string requestingUsername);
    Task<VehicleDto?> GetDetailAsync(string modelName);
    Task<IReadOnlyList<VehicleDto>> FilterAsync(VehicleFilter criteria);
}
