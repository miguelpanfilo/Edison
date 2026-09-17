using Edison.Common.Models;
using Edison.Common.Protocol;
using Edison.Server.Persistence.Interfaces;
using Edison.Server.Services.Interfaces;

namespace Edison.Server.Services;

public class ReservationService : IReservationService
{
    private readonly IVehicleRepository _vehicleRepository;
    private readonly IReservationRepository _reservationRepository;

    public ReservationService(IVehicleRepository vehicleRepository, IReservationRepository reservationRepository)
    {
        _vehicleRepository = vehicleRepository;
        _reservationRepository = reservationRepository;
    }

    public (StatusCode Status, Guid ReservationId) RequestReservation(string vehicleModelName, string requestingUsername)
    {
        if (string.IsNullOrWhiteSpace(vehicleModelName))
            return (StatusCode.InvalidData, Guid.Empty);

        if (_vehicleRepository.GetByName(vehicleModelName) == null)
            return (StatusCode.NotFound, Guid.Empty);

        if (!_vehicleRepository.TryReserveUnit(vehicleModelName))
            return (StatusCode.NoStock, Guid.Empty);

        ReservationDto reservation = new ReservationDto
        {
            Id                 = Guid.NewGuid(),
            VehicleModelName   = vehicleModelName,
            RequestingUsername = requestingUsername,
            CreationDate       = DateTime.Now,
            State              = ReservationState.Pending,
            LastUpdateDate     = DateTime.Now
        };

        _reservationRepository.Add(reservation);
        return (StatusCode.Ok, reservation.Id);
    }
}
