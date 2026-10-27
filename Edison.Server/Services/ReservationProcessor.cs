using Edison.Common.Models;
using Edison.Server.Persistence.Interfaces;

namespace Edison.Server.Services;

public class ReservationProcessor
{
    private readonly Guid _reservationId;
    private readonly int _delaySeconds;
    private readonly IReservationRepository _reservationRepository;
    private readonly IVehicleRepository _vehicleRepository;

    public ReservationProcessor(Guid reservationId, int delaySeconds,
        IReservationRepository reservationRepository, IVehicleRepository vehicleRepository)
    {
        _reservationId = reservationId;
        _delaySeconds = delaySeconds;
        _reservationRepository = reservationRepository;
        _vehicleRepository = vehicleRepository;
    }

    public async Task ProcessAsync()
    {
        await Task.Delay(TimeSpan.FromSeconds(_delaySeconds));

        ReservationDto? reservation = await _reservationRepository.GetByIdAsync(_reservationId);
        if (reservation == null || reservation.State != ReservationState.Pending)
            return;

        bool vehicleExists = await _vehicleRepository.GetByNameAsync(reservation.VehicleModelName) != null;
        ReservationState newState = vehicleExists ? ReservationState.Confirmed : ReservationState.Rejected;

        bool transitioned = false;
        await _reservationRepository.TryUpdateAsync(_reservationId, r =>
        {
            if (r.State != ReservationState.Pending)
                return;
            r.State = newState;
            r.LastUpdateDate = DateTime.Now;
            transitioned = true;
        });

        if (transitioned)
        {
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
