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

        ReservationDto? reservation = _reservationRepository.GetById(_reservationId);
        if (reservation == null || reservation.State != ReservationState.Pending)
            return;

        bool vehicleExists = _vehicleRepository.GetByName(reservation.VehicleModelName) != null;
        ReservationState newState = vehicleExists ? ReservationState.Confirmed : ReservationState.Rejected;

        bool transitioned = false;
        _reservationRepository.TryUpdate(_reservationId, r =>
        {
            if (r.State != ReservationState.Pending || cancellationToken.IsCancellationRequested)
                return;
            r.State = newState;
            r.LastUpdateDate = DateTime.Now;
            reservation.State = r.State;
            reservation.LastUpdateDate = r.LastUpdateDate;
            transitioned = true;
        });

        if (transitioned)
        {
            if (newState == ReservationState.Confirmed)
                await _receiptService.GenerateAsync(reservation);

            string stateLabel = newState switch
            {
                ReservationState.Confirmed => "Confirmada",
                ReservationState.Rejected  => "Rechazada",
                _                          => newState.ToString()
            };
            Console.WriteLine($"Reserva {_reservationId} resuelta: {stateLabel}.");
        }
    }
}
