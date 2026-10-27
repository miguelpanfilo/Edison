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
    private readonly ReceiptService _receiptService;
    private readonly Dictionary<Guid, CancellationTokenSource> _pending = new();
    private readonly List<Task> _processingTasks = new();
    private readonly object _processingLock = new();

    public ReservationService(IVehicleRepository vehicleRepository,
        IReservationRepository reservationRepository, int confirmationSeconds, ReceiptService receiptService)
    {
        _vehicleRepository = vehicleRepository;
        _reservationRepository = reservationRepository;
        _confirmationSeconds = confirmationSeconds;
        _receiptService = receiptService;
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
        lock (_processingLock)
        {
            var cancellation = new CancellationTokenSource();
            _pending.Add(reservation.Id, cancellation);
            _processingTasks.RemoveAll(task => task.IsCompleted);
            _processingTasks.Add(ProcessReservationAsync(reservation.Id, cancellation));
        }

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

        lock (_processingLock)
        {
            if (_pending.TryGetValue(reservationId, out var cancellation))
                cancellation.Cancel();
        }

        return await _vehicleRepository.TryReleaseUnitAsync(modelName!) ? StatusCode.Ok : StatusCode.InternalError;
    }

    public async Task<IReadOnlyList<ReservationDto>> GetReservationsAsync(string requestingUsername)
    {
        List<ReservationDto> reservations = await _reservationRepository.GetByUsernameAsync(requestingUsername);
        return reservations.OrderByDescending(r => r.CreationDate).ToList().AsReadOnly();
    }

    private async Task ProcessReservationAsync(Guid reservationId, CancellationTokenSource cancellation)
    {
        try
        {
            var processor = new ReservationProcessor(reservationId, _confirmationSeconds,
                _reservationRepository, _vehicleRepository, _receiptService);
            await processor.ProcessAsync(cancellation.Token);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Error al procesar la reserva {reservationId}: {ex.Message}");
        }
        finally
        {
            lock (_processingLock)
            {
                _pending.Remove(reservationId);
                cancellation.Dispose();
            }
        }
    }

    public async Task StopAsync()
    {
        Task[] tasks;
        lock (_processingLock)
        {
            foreach (var cancellation in _pending.Values.ToArray())
                cancellation.Cancel();
            tasks = _processingTasks.ToArray();
        }

        await Task.WhenAll(tasks);
    }
}
