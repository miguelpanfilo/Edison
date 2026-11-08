using System.Text.Json;
using System.Text.Json.Serialization;
using Edison.Common.Models;

namespace Edison.Common.Events;

public static class EventCodec
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) }
    };

    public static byte[] Serialize<TPayload>(EventMessage<TPayload> message)
    {
        Validate(message);
        return JsonSerializer.SerializeToUtf8Bytes(message, Options);
    }

    public static EventMessage<TPayload> Deserialize<TPayload>(ReadOnlySpan<byte> body)
    {
        EventMessage<TPayload>? message = JsonSerializer.Deserialize<EventMessage<TPayload>>(body, Options);
        Require(message != null, "El evento no puede ser null.");
        Validate(message!);
        return message!;
    }

    private static void Validate<TPayload>(EventMessage<TPayload> message)
    {
        Require(message != null, "El evento no puede ser null.");
        Require(message!.EventId != Guid.Empty, "EventId no puede estar vacío.");
        Require(message.ContractVersion == 1, "Versión de contrato no soportada.");
        Require(message.OccurredAt != default, "Falta la fecha del evento.");
        Require(message.EntityVersion > 0, "EntityVersion debe ser positiva.");

        switch (message.Payload)
        {
            case VehicleEventPayload vehicle:
                Require(message.EventType is EventTypes.VehicleCreated or EventTypes.VehicleModified
                    or EventTypes.VehicleDeleted or EventTypes.VehicleReactivated, "Tipo de evento incompatible con vehículo.");
                Require(!string.IsNullOrWhiteSpace(vehicle.ModelName), "Falta el nombre del modelo.");
                Require(vehicle.Price > 0, "El precio debe ser positivo.");
                Require(vehicle.Stock >= 0 && vehicle.ReservedUnits >= 0 && vehicle.ReservedUnits <= vehicle.Stock,
                    "Stock y unidades reservadas incompatibles.");
                Require(vehicle.IsActive == (message.EventType != EventTypes.VehicleDeleted),
                    "El estado activo no corresponde al tipo de evento.");
                break;

            case ReservationEventPayload reservation:
                Require(message.EventType is EventTypes.ReservationConfirmed or EventTypes.ReservationCancelled,
                    "Tipo de evento incompatible con reserva.");
                Require(reservation.ReservationId != Guid.Empty, "Falta el identificador de reserva.");
                Require(!string.IsNullOrWhiteSpace(reservation.VehicleModelName)
                    && !string.IsNullOrWhiteSpace(reservation.RequestingUsername), "Falta modelo o usuario de la reserva.");
                Require(reservation.CreationDate != default && reservation.LastUpdateDate >= reservation.CreationDate,
                    "Fechas de reserva inválidas.");
                Require(reservation.ReservedPrice == null || reservation.ReservedPrice > 0, "Precio reservado inválido.");
                Require(reservation.SaleId == null, "Una confirmación o cancelación no puede tener una venta asociada.");
                if (message.EventType == EventTypes.ReservationConfirmed)
                    Require(reservation.State == ReservationState.Confirmed && reservation.PreviousState == ReservationState.Pending,
                        "La confirmación debe pasar de pendiente a confirmada.");
                else
                    Require(reservation.State == ReservationState.Cancelled
                        && reservation.PreviousState is ReservationState.Pending or ReservationState.Confirmed,
                        "La cancelación debe indicar si la reserva era pendiente o confirmada.");
                break;

            case SaleEventPayload sale:
                Require(message.EventType == EventTypes.SaleRegistered, "Tipo de evento incompatible con venta.");
                Require(sale.SaleId != Guid.Empty && sale.PaymentId != Guid.Empty && sale.ReservationId != Guid.Empty,
                    "Falta identificador de venta, pago o reserva.");
                Require(sale.ReservationVersion > 0 && sale.ReservationState == ReservationState.Confirmed,
                    "La venta debe identificar la versión posterior de una reserva confirmada.");
                Require(!string.IsNullOrWhiteSpace(sale.VehicleModelName)
                    && !string.IsNullOrWhiteSpace(sale.VehicleDescription)
                    && !string.IsNullOrWhiteSpace(sale.BuyerUsername), "Faltan datos históricos de vehículo o comprador.");
                Require(sale.Amount > 0 && sale.SoldAt != default, "Importe o fecha de venta inválidos.");
                Require(message.EntityVersion == 1, "La venta registrada es un hecho inmutable de versión 1.");
                break;

            default:
                throw new JsonException("Payload ausente o no soportado.");
        }
    }

    private static void Require(bool condition, string error)
    {
        if (!condition)
            throw new JsonException(error);
    }
}
