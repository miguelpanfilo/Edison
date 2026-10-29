using Edison.Common.Models;
using Edison.Common.Protocol;

namespace Edison.Server.Services.Interfaces;

public interface IReservationService
{
    Task<(StatusCode Status, Guid ReservationId)> RequestReservationAsync(string vehicleModelName, string requestingUsername);

    Task<StatusCode> CancelReservationAsync(Guid reservationId, string requestingUsername);

    Task<IReadOnlyList<ReservationDto>> GetReservationsAsync(string requestingUsername);
}
