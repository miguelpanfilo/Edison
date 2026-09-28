using Edison.Common.Models;
using Edison.Common.Protocol;
using Edison.Server.Persistence.Interfaces;
using Edison.Server.Services.Interfaces;

namespace Edison.Server.Services;

public class ReservationService : IReservationService
{
    private readonly IVehicleRepository _vehicleRepository;
    private readonly IReservationRepository _reservationRepository;

    private readonly int _confirmationSeconds;

    public ReservationService(IVehicleRepository vehicleRepository,
        IReservationRepository reservationRepository, int confirmationSeconds)
    {
        _vehicleRepository = vehicleRepository;
        _reservationRepository = reservationRepository;
        _confirmationSeconds = confirmationSeconds;
    }

    public (StatusCode Status, Guid ReservationId) RequestReservation(string vehicleModelName, string requestingUsername)
    {
        if (string.IsNullOrWhiteSpace(vehicleModelName))
            return (StatusCode.InvalidData, Guid.Empty);

        if (_vehicleRepository.GetByName(vehicleModelName) == null)
            return (StatusCode.NotFound, Guid.Empty);

        if (!_vehicleRepository.TryReserveUnit(vehicleModelName))
            return (StatusCode.NoStock, Guid.Empty);

        DateTime now = DateTime.Now;
        ReservationDto reservation = new ReservationDto
        {
            Id                 = Guid.NewGuid(),
            VehicleModelName   = vehicleModelName,
            RequestingUsername = requestingUsername,
            CreationDate       = now,
            State              = ReservationState.Pending,
            LastUpdateDate     = now
        };

        _reservationRepository.Add(reservation);

        ReservationProcessor processor = new ReservationProcessor(
            reservation.Id, _confirmationSeconds, _reservationRepository, _vehicleRepository);
        Thread thread = new Thread(processor.Process) { IsBackground = true };
        thread.Start();

        return (StatusCode.Ok, reservation.Id);
    }

    public StatusCode CancelReservation(Guid reservationId, string requestingUsername)
    {
        if (reservationId == Guid.Empty)
            return StatusCode.InvalidData;

        ReservationDto? reservation = _reservationRepository.GetById(reservationId);
        if (reservation == null ||
            !string.Equals(reservation.RequestingUsername, requestingUsername, StringComparison.OrdinalIgnoreCase))
            return StatusCode.NotFound;

        if (!_reservationRepository.TryCancel(reservationId, requestingUsername, out string? modelName))
            return StatusCode.OperationNotAllowed;

        return _vehicleRepository.TryReleaseUnit(modelName!)
            ? StatusCode.Ok
            : StatusCode.InternalError;
    }

    public IReadOnlyList<ReservationDto> GetReservations(string requestingUsername)
    {
        return _reservationRepository.GetByUsername(requestingUsername)
            .OrderByDescending(r => r.CreationDate)
            .ToList();
    }
}
