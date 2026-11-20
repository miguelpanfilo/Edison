using System.Globalization;
using Edison.PaymentsClient.Api;

namespace Edison.PaymentsClient.UI;

public static class Format
{
    private static readonly CultureInfo Uruguay = CultureInfo.GetCultureInfo("es-UY");

    public static string Money(int? amount) => amount.HasValue ? $"$ {amount.Value.ToString("N0", Uruguay)}" : "-";

    public static string ReservationState(string state) => state switch
    {
        "Pending" => "Pendiente",
        "Confirmed" => "Confirmada",
        "Rejected" => "Rechazada",
        "Cancelled" => "Cancelada",
        "Sold" => "Vendida",
        _ => state
    };

    public static string PaymentState(string state) => state switch
    {
        "Pending" => "Pendiente",
        "Accredited" => "Acreditado",
        "Rejected" => "Rechazado",
        "Sold" => "Venta registrada",
        "AuthorizationDenied" => "Autorización denegada",
        _ => state
    };

    public static string Processing(string processing) => processing switch
    {
        "NotRequested" => "sin procesar",
        "InProgress" => "en proceso",
        "Completed" => "terminado",
        _ => processing
    };

    public static string Denial(string code) => code switch
    {
        "ReservationNotFound" => "la reserva no existe o no es suya",
        "InvalidState" => "la reserva no está confirmada",
        "AmountNotAvailable" => "la reserva no tiene precio reservado",
        "ConflictingAttempt" => "la reserva ya tiene otro pago en curso o acreditado",
        "AlreadySold" => "la reserva ya está pagada",
        _ => code
    };

    public static string Notification(string notification) => notification switch
    {
        "Pending" => "aviso al servidor principal pendiente",
        "Delivered" => "venta notificada al servidor principal",
        _ => notification
    };

    public static string Release(string release) => release switch
    {
        "Pending" => "liberación de la reserva pendiente",
        "Completed" => "reserva liberada para otro pago",
        _ => release
    };

    public static string Payment(PaymentAttempt attempt)
    {
        string text = $"{PaymentState(attempt.State)} | {Money(attempt.AuthorizedAmount)} | {Processing(attempt.Processing)}";
        if (attempt.DenialCode != null)
            text += $" | {Denial(attempt.DenialCode)}";
        if (attempt.Notification != null)
            text += $" | {Notification(attempt.Notification)}";
        if (attempt.Release != null)
            text += $" | {Release(attempt.Release)}";
        return text;
    }
}
