using System.Globalization;
using Edison.PaymentsClient.Api;

namespace Edison.PaymentsClient.UI;

public static class Format
{
    private static readonly CultureInfo Uruguay = CultureInfo.GetCultureInfo("es-UY");

    public static string Money(int? amount) => amount.HasValue ? $"$ {amount.Value.ToString("N0", Uruguay)}" : "-";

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
        "Failed" => "el servidor principal rechazó el aviso",
        _ => notification
    };

    public static string Release(string release) => release switch
    {
        "Pending" => "liberación de la reserva pendiente",
        "Completed" => "reserva liberada para otro pago",
        _ => release
    };

    public static string Date(string timestamp) =>
        DateTime.TryParse(timestamp, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date)
            ? date.ToString("dd/MM HH:mm", Uruguay)
            : timestamp;

    public static string Payment(PaymentAttempt attempt)
    {
        string text = $"{PaymentState(attempt.State)}, {Money(attempt.AuthorizedAmount)}";
        string detail = PaymentDetail(attempt);
        return detail.Length > 0 ? $"{text} ({detail})" : text;
    }

    public static string PaymentDetail(PaymentAttempt attempt)
    {
        List<string> parts = new();
        if (attempt.State == "Pending")
            parts.Add(Processing(attempt.Processing));
        if (attempt.DenialCode != null)
            parts.Add(Denial(attempt.DenialCode));
        if (attempt.Notification != null)
            parts.Add(Notification(attempt.Notification));
        if (attempt.Release != null)
            parts.Add(Release(attempt.Release));
        return string.Join(", ", parts);
    }
}
