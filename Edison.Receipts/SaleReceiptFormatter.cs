using System.Globalization;
using Edison.Common.Events;

namespace Edison.Receipts;

public static class SaleReceiptFormatter
{
    // El texto se compara byte a byte con el archivo existente: no puede depender del sistema operativo,
    // la cultura ni la zona horaria del worker que lo genera.
    public static string Format(SaleEventPayload sale)
    {
        string[] lines =
        {
            "Comprobante de venta",
            $"Venta: {sale.SaleId}",
            $"Fecha de venta: {sale.SoldAt.ToString("yyyy-MM-dd HH:mm:ss zzz", CultureInfo.InvariantCulture)}",
            $"Comprador: {sale.BuyerUsername}",
            $"Vehículo: {sale.VehicleModelName}",
            $"Descripción: {sale.VehicleDescription}",
            $"Importe: {sale.Amount.ToString(CultureInfo.InvariantCulture)}",
            $"Reserva: {sale.ReservationId}",
            $"Pago: {sale.PaymentId}"
        };
        return string.Join('\n', lines) + "\n";
    }
}
