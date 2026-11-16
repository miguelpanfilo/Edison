using System.Net.Http.Json;
using Edison.Common.Events;

namespace Edison.Receipts;

public class SaleReceiptNotifier
{
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(10);

    private readonly HttpClient _http = new HttpClient { Timeout = RequestTimeout };
    private readonly Uri _url;

    public SaleReceiptNotifier(Uri url)
    {
        _url = url;
    }

    public string Host => _url.Host;

    // Un solo intento: un fallo se registra y no se reintenta, para no demorar ni reencolar la venta.
    public async Task NotifyAsync(SaleEventPayload sale, Guid eventId, string fileName, bool repeated,
        string instance, CancellationToken cancellationToken)
    {
        // "content" es el campo que muestra Discord; otros destinos, como webhook.site, reciben el JSON completo.
        var payload = new
        {
            content = $"Comprobante de la venta {sale.SaleId} generado: {fileName}",
            saleId = sale.SaleId,
            eventId,
            fileName,
            repeated
        };

        try
        {
            using HttpResponseMessage response = await _http.PostAsJsonAsync(_url, payload, cancellationToken);
            if (response.IsSuccessStatusCode)
                Console.WriteLine($"[{instance}] Notificación del comprobante de la venta {sale.SaleId} enviada a {Host} ({(int)response.StatusCode}).");
            else
                Console.Error.WriteLine($"[{instance}] {Host} rechazó la notificación del comprobante de la venta {sale.SaleId}: {(int)response.StatusCode} {response.ReasonPhrase}. El comprobante se conserva y no se reintenta.");
        }
        catch (Exception ex) when ((ex is HttpRequestException or TaskCanceledException) && !cancellationToken.IsCancellationRequested)
        {
            string reason = ex is TaskCanceledException ? $"sin respuesta en {RequestTimeout.TotalSeconds} s" : ex.Message.TrimEnd('.');
            Console.Error.WriteLine($"[{instance}] No se pudo notificar el comprobante de la venta {sale.SaleId} a {Host}: {reason}. El comprobante se conserva y no se reintenta.");
        }
    }
}
