using Edison.Common.Events;
using Edison.Common.Models;

namespace Edison.Server.Events;

public static class EventFactory
{
    private const int ContractVersion = 1;

    public static EventMessage<VehicleEventPayload> Vehicle(string eventType, VehicleDto vehicle, long version)
    {
        return Create(eventType, version, new VehicleEventPayload
        {
            ModelName = vehicle.ModelName,
            Price = vehicle.Price,
            Stock = vehicle.Stock,
            ReservedUnits = vehicle.ReservedUnits,
            IsActive = vehicle.IsActive
        });
    }

    public static EventMessage<ReservationEventPayload> Reservation(string eventType, ReservationDto reservation,
        ReservationState previousState, long version)
    {
        return Create(eventType, version, new ReservationEventPayload
        {
            ReservationId = reservation.Id,
            VehicleModelName = reservation.VehicleModelName,
            RequestingUsername = reservation.RequestingUsername,
            CreationDate = reservation.CreationDate,
            State = reservation.State,
            PreviousState = previousState,
            ReservedPrice = reservation.ReservedPrice,
            LastUpdateDate = reservation.LastUpdateDate,
            SaleId = null
        });
    }

    public static EventMessage<SaleEventPayload> Sale(SaleDto sale, long reservationVersion)
    {
        return Create(EventTypes.SaleRegistered, 1, new SaleEventPayload
        {
            SaleId = sale.Id,
            PaymentId = sale.PaymentId,
            ReservationId = sale.ReservationId,
            ReservationVersion = reservationVersion,
            ReservationState = ReservationState.Sold,
            VehicleModelName = sale.VehicleModelName,
            VehicleDescription = sale.VehicleDescription,
            BuyerUsername = sale.BuyerUsername,
            Amount = sale.Amount,
            SoldAt = sale.SoldAt
        });
    }

    private static EventMessage<TPayload> Create<TPayload>(string eventType, long version, TPayload payload)
    {
        return new EventMessage<TPayload>
        {
            EventId = Guid.NewGuid(),
            EventType = eventType,
            ContractVersion = ContractVersion,
            OccurredAt = DateTimeOffset.Now,
            EntityVersion = version,
            Payload = payload
        };
    }
}
