using Edison.Common.Events;
using Edison.Common.Models;
using Edison.Statistics.Persistence;

namespace Edison.Statistics.Projections;

public static class EventProjector
{
    public static bool Apply(StatisticsState state, EventMessage<VehicleEventPayload> message)
    {
        VehicleEventPayload vehicle = message.Payload;
        if (state.Vehicles.TryGetValue(vehicle.ModelName, out VehicleRecord? current) && message.EntityVersion <= current.Version)
            return false;

        state.Vehicles[vehicle.ModelName] = new VehicleRecord
        {
            ModelName = vehicle.ModelName,
            Price = vehicle.Price,
            Stock = vehicle.Stock,
            ReservedUnits = vehicle.ReservedUnits,
            IsActive = vehicle.IsActive,
            Version = message.EntityVersion
        };
        return true;
    }

    public static bool Apply(StatisticsState state, EventMessage<ReservationEventPayload> message)
    {
        ReservationEventPayload reservation = message.Payload;
        if (state.Reservations.TryGetValue(reservation.ReservationId, out ReservationRecord? current) && message.EntityVersion <= current.Version)
            return false;

        state.Reservations[reservation.ReservationId] = new ReservationRecord
        {
            ReservationId = reservation.ReservationId,
            VehicleModelName = reservation.VehicleModelName,
            RequestingUsername = reservation.RequestingUsername,
            State = reservation.State,
            ReservedPrice = reservation.ReservedPrice,
            CreationDate = reservation.CreationDate,
            LastUpdateDate = reservation.LastUpdateDate,
            Version = message.EntityVersion
        };
        return true;
    }

    public static bool Apply(StatisticsState state, EventMessage<SaleEventPayload> message)
    {
        SaleEventPayload sale = message.Payload;
        if (state.Sales.ContainsKey(sale.SaleId))
            return false;

        state.Sales[sale.SaleId] = new SaleRecord
        {
            SaleId = sale.SaleId,
            PaymentId = sale.PaymentId,
            ReservationId = sale.ReservationId,
            ReservationVersion = sale.ReservationVersion,
            VehicleModelName = sale.VehicleModelName,
            VehicleDescription = sale.VehicleDescription,
            BuyerUsername = sale.BuyerUsername,
            Amount = sale.Amount,
            SoldAt = sale.SoldAt
        };

        if (!state.Reservations.TryGetValue(sale.ReservationId, out ReservationRecord? reservation))
        {
            state.Reservations[sale.ReservationId] = new ReservationRecord
            {
                ReservationId = sale.ReservationId,
                VehicleModelName = sale.VehicleModelName,
                RequestingUsername = sale.BuyerUsername,
                State = ReservationState.Sold,
                ReservedPrice = sale.Amount,
                CreationDate = sale.SoldAt,
                LastUpdateDate = sale.SoldAt,
                Version = sale.ReservationVersion
            };
        }
        else if (sale.ReservationVersion > reservation.Version)
        {
            reservation.State = ReservationState.Sold;
            reservation.LastUpdateDate = sale.SoldAt;
            reservation.Version = sale.ReservationVersion;
        }
        return true;
    }
}
