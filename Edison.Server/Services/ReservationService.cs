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

    public async Task<(StatusCode Status, Guid ReservationId)> RequestReservationAsync(string vehicleModelName, string requestingUsername)
    {
        if (string.IsNullOrWhiteSpace(vehicleModelName))
            return (StatusCode.InvalidData, Guid.Empty);

        if (await _vehicleRepository.GetByNameAsync(vehicleModelName) == null)
            return (StatusCode.NotFound, Guid.Empty);

        if (!await _vehicleRepository.TryReserveUnitAsync(vehicleModelName))
            return (StatusCode.NoStock, Guid.Empty);

        DateTime now = DateTime.Now;
        ReservationDto reservation = new ReservationDto
        {
            Id = Guid.NewGuid(),
            VehicleModelName = vehicleModelName,
            RequestingUsername = requestingUsername,
            CreationDate = now,
            State = ReservationState.Pending,
            LastUpdateDate = now
        };

        await _reservationRepository.AddAsync(reservation);

        ReservationProcessor processor = new ReservationProcessor(reservation.Id, _confirmationSeconds, _reservationRepository, _vehicleRepository);
        _ = Task.Run(processor.ProcessAsync);

        return (StatusCode.Ok, reservation.Id);
    }

    public async Task<StatusCode> CancelReservationAsync(Guid reservationId, string requestingUsername)
    {
        if (reservationId == Guid.Empty)
            return StatusCode.InvalidData;

        ReservationDto? reservation = await _reservationRepository.GetByIdAsync(reservationId);
        if (reservation == null || !string.Equals(reservation.RequestingUsername, requestingUsername, StringComparison.OrdinalIgnoreCase))
            return StatusCode.NotFound;

        var (cancelled, modelName) = await _reservationRepository.TryCancelAsync(reservationId, requestingUsername);
        if (!cancelled)
            return StatusCode.OperationNotAllowed;

        return await _vehicleRepository.TryReleaseUnitAsync(modelName!) ? StatusCode.Ok : StatusCode.InternalError;
    }

    public async Task<IReadOnlyList<ReservationDto>> GetReservationsAsync(string requestingUsername)
    {
        List<ReservationDto> reservations = await _reservationRepository.GetByUsernameAsync(requestingUsername);
        return reservations.OrderByDescending(r => r.CreationDate).ToList().AsReadOnly();
    }
}
