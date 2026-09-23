using Edison.Common.Models;
using Edison.Common.Protocol;

namespace Edison.Server.Services.Interfaces;

public interface IReservationService
{
    (StatusCode Status, Guid ReservationId) RequestReservation(string vehicleModelName, string requestingUsername);

    StatusCode CancelReservation(Guid reservationId, string requestingUsername);

    IReadOnlyList<ReservationDto> GetReservations(string requestingUsername);
}
