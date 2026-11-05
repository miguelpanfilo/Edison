using Edison.Common.Models;
using Edison.Server.Persistence.Interfaces;

namespace Edison.Server.Services;

public class ReservationProcessor
{
    private readonly Guid _reservationId;
    private readonly int _delaySeconds;
    private readonly IReservationRepository _reservationRepository;
    private readonly IVehicleRepository _vehicleRepository;
    private readonly ReceiptService _receiptService;

    public ReservationProcessor(Guid reservationId, int delaySeconds,
        IReservationRepository reservationRepository, IVehicleRepository vehicleRepository,
        ReceiptService receiptService)
    {
        _reservationId = reservationId;
        _delaySeconds = delaySeconds;
        _reservationRepository = reservationRepository;
        _vehicleRepository = vehicleRepository;
        _receiptService = receiptService;
    }

    public async Task ProcessAsync(CancellationToken cancellationToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(_delaySeconds), cancellationToken);

        ReservationDto? reservation = await _reservationRepository.GetByIdAsync(_reservationId);
        if (reservation == null || reservation.State != ReservationState.Pending)
            return;

        VehicleDto? vehicle = await _vehicleRepository.GetByNameAsync(reservation.VehicleModelName);
        bool vehicleExists = vehicle?.IsActive == true;
        ReservationState newState = vehicleExists ? ReservationState.Confirmed : ReservationState.Rejected;

        cancellationToken.ThrowIfCancellationRequested();
        DateTime confirmationDate = DateTime.Now;
        bool transitioned = await _reservationRepository.TryResolveAsync(_reservationId, newState, confirmationDate);

        if (transitioned)
        {
            reservation.State = newState;
            reservation.LastUpdateDate = confirmationDate;
            if (newState == ReservationState.Confirmed)
                await _receiptService.GenerateAsync(reservation);

            string stateLabel = newState switch
            {
                ReservationState.Confirmed => "Confirmada",
                ReservationState.Rejected  => "Rechazada",
                _ => newState.ToString()
            };
            Console.WriteLine($"Reserva {_reservationId} resuelta: {stateLabel}.");
        }
    }
}
