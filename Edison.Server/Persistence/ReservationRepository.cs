using Edison.Common.Models;
using Edison.Server.Persistence.Interfaces;

namespace Edison.Server.Persistence;

public class ReservationRepository : IReservationRepository
{
    private readonly Dictionary<Guid, ReservationDto> _reservations = new();
    private readonly object _lock = new();

    public void Add(ReservationDto reservation)
    {
        lock (_lock)
            _reservations[reservation.Id] = Copy(reservation);
    }

    public ReservationDto? GetById(Guid id)
    {
        lock (_lock)
            return _reservations.TryGetValue(id, out var r) ? Copy(r) : null;
    }

    public List<ReservationDto> GetByUsername(string username)
    {
        lock (_lock)
            return _reservations.Values
                .Where(r => string.Equals(r.RequestingUsername, username, StringComparison.OrdinalIgnoreCase))
                .Select(Copy)
                .ToList();
    }

    public bool TryUpdate(Guid id, Action<ReservationDto> update)
    {
        lock (_lock)
        {
            if (!_reservations.TryGetValue(id, out var reservation))
                return false;

            update(reservation);
            return true;
        }
    }

    public bool TryCancel(Guid id, string username, out string? vehicleModelName)
    {
        lock (_lock)
        {
            vehicleModelName = null;
            if (!_reservations.TryGetValue(id, out ReservationDto? reservation) ||
                !string.Equals(reservation.RequestingUsername, username, StringComparison.OrdinalIgnoreCase) ||
                reservation.State is not (ReservationState.Pending or ReservationState.Confirmed))
                return false;

            reservation.State = ReservationState.Cancelled;
            reservation.LastUpdateDate = DateTime.Now;
            vehicleModelName = reservation.VehicleModelName;
            return true;
        }
    }

    private static ReservationDto Copy(ReservationDto original)
    {
        return new ReservationDto
        {
            Id                 = original.Id,
            VehicleModelName   = original.VehicleModelName,
            RequestingUsername = original.RequestingUsername,
            CreationDate       = original.CreationDate,
            State              = original.State,
            LastUpdateDate     = original.LastUpdateDate
        };
    }
}
