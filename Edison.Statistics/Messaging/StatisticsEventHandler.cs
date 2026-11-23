using Edison.Common.Events;
using Edison.Statistics.Persistence;
using Edison.Statistics.Projections;

namespace Edison.Statistics.Messaging;

public class StatisticsEventHandler
{
    private readonly JsonStatisticsStore _store;
    private readonly StatisticsChangeNotifier _notifier;
    private readonly Action _onStoreFailure;

    public StatisticsEventHandler(JsonStatisticsStore store, StatisticsChangeNotifier notifier, Action onStoreFailure)
    {
        _store = store;
        _notifier = notifier;
        _onStoreFailure = onStoreFailure;
    }

    public Task HandleVehicleAsync(EventMessage<VehicleEventPayload> message, CancellationToken cancellationToken) =>
        HandleAsync(message.EventId, message.EventType, message.Payload.ModelName,
            state => EventProjector.Apply(state, message), cancellationToken);

    public Task HandleReservationAsync(EventMessage<ReservationEventPayload> message, CancellationToken cancellationToken) =>
        HandleAsync(message.EventId, message.EventType, message.Payload.VehicleModelName,
            state => EventProjector.Apply(state, message), cancellationToken);

    public Task HandleSaleAsync(EventMessage<SaleEventPayload> message, CancellationToken cancellationToken) =>
        HandleAsync(message.EventId, message.EventType, message.Payload.VehicleModelName,
            state => EventProjector.Apply(state, message), cancellationToken);

    private async Task HandleAsync(Guid eventId, string eventType, string modelName,
        Func<StatisticsState, bool> apply, CancellationToken cancellationToken)
    {
        bool changed;
        try
        {
            changed = await _store.UpdateAsync(eventId, apply);
        }
        catch (StatisticsStoreException ex)
        {
            Console.Error.WriteLine($"Error: {ex.Message} Se detiene el consumo; el evento {eventId} queda sin confirmar.");
            _onStoreFailure();
            throw new OperationCanceledException(cancellationToken);
        }

        if (!changed)
        {
            Console.WriteLine($"Evento {eventId} ({eventType}) descartado: repetido o con una versión anterior a la guardada.");
            return;
        }

        StatisticsChange change = await _store.ReadAsync(state => new StatisticsChange(eventType,
            StatisticsCalculator.ForModel(state, modelName), StatisticsCalculator.General(state)));
        _notifier.Notify(change);
    }
}
