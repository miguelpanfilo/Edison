using Edison.Common.Models;

namespace Edison.Server.Persistence.Interfaces;

public interface IReservationRepository
{
    Task AddAsync(ReservationDto reservation);
    Task<ReservationDto?> GetByIdAsync(Guid id);
    Task<List<ReservationDto>> GetByUsernameAsync(string username);
    Task<bool> TryUpdateAsync(Guid id, Action<ReservationDto> update);
    Task<(bool Cancelled, string? VehicleModelName)> TryCancelAsync(Guid id, string username);
}
