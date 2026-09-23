using Edison.Common.Models;

namespace Edison.Server.Persistence.Interfaces;

public interface IReservationRepository
{
    void Add(ReservationDto reservation);

    ReservationDto? GetById(Guid id);

    List<ReservationDto> GetByUsername(string username);

    bool TryUpdate(Guid id, Action<ReservationDto> update);

    bool TryCancel(Guid id, string username, out string? vehicleModelName);
}
