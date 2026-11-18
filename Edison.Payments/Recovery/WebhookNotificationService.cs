using System.Net.Http.Json;
using Edison.Payments.Configuration;
using Edison.Payments.Persistence.Interfaces;

namespace Edison.Payments.Recovery;

public class WebhookNotificationService : BackgroundService
{
    private static readonly TimeSpan InitialDelay = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(10);

    private readonly IPaymentRepository _repository;
    private readonly HttpClient _httpClient;
    private readonly ILogger<WebhookNotificationService> _logger;

    public WebhookNotificationService(IPaymentRepository repository, ILogger<WebhookNotificationService> logger)
    {
        _repository = repository;
        _logger = logger;
        _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        _httpClient.DefaultRequestHeaders.Add("x-internal-key", PaymentsConfig.InternalApiKey);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(InitialDelay, stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            if (PaymentsConfig.WebhookEnabled)
                await ProcessPendingWebhooksAsync(stoppingToken);

            await Task.Delay(Interval, stoppingToken);
        }
    }

    private async Task ProcessPendingWebhooksAsync(CancellationToken cancellationToken)
    {
        IEnumerable<PendingWebhookDto> pending;
        try
        {
            pending = await _repository.GetPendingWebhooksAsync();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Error al leer webhooks pendientes. Se reintenta en el próximo ciclo.");
            return;
        }

        foreach (PendingWebhookDto notification in pending)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            await SendWebhookAsync(notification, cancellationToken);
        }
    }

    private async Task SendWebhookAsync(PendingWebhookDto notification, CancellationToken cancellationToken)
    {
        try
        {
            var payload = new
            {
                paymentId = notification.AttemptId,
                reservationId = notification.ReservationId,
                amount = notification.Amount,
                soldAt = notification.SoldAt
            };

            HttpResponseMessage response = await _httpClient.PostAsJsonAsync(
                PaymentsConfig.WebhookUrl, payload, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                await _repository.DeletePendingActionAsync(notification.ActionId);
                await _repository.MarkAsSoldAsync(notification.AttemptId);
                _logger.LogInformation("Acreditación confirmada para intento {AttemptId}.", notification.AttemptId);
                return;
            }

            int status = (int)response.StatusCode;
            if (status >= 500)
            {
                TimeSpan delay = CalculateBackoff(notification.Attempts);
                await _repository.UpdateWebhookAttemptAsync(notification.ActionId, DateTime.Now.Add(delay));
                _logger.LogWarning("Fallo temporal en webhook para intento {AttemptId} ({Status}). Reintento en {Delay}s.",
                    notification.AttemptId, status, (int)delay.TotalSeconds);
                return;
            }

            string body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (status == 409)
            {
                _logger.LogWarning("Acreditación ya registrada para intento {AttemptId}. Limpiando acción pendiente.",
                    notification.AttemptId);
                await _repository.DeletePendingActionAsync(notification.ActionId);
                await _repository.MarkAsSoldAsync(notification.AttemptId);
                return;
            }
            _logger.LogError("Fallo permanente en webhook para intento {AttemptId}: {Status} {Body}.",
                notification.AttemptId, status, body);
            await _repository.DeletePendingActionAsync(notification.ActionId);
        }
        catch (Exception ex) when (ex is OperationCanceledException && cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            TimeSpan delay = CalculateBackoff(notification.Attempts);
            try { await _repository.UpdateWebhookAttemptAsync(notification.ActionId, DateTime.Now.Add(delay)); }
            catch (Exception dbEx) { _logger.LogError(dbEx, "No se pudo actualizar el reintento para intento {AttemptId}.", notification.AttemptId); }
            _logger.LogWarning(ex, "Error al enviar webhook para intento {AttemptId}. Reintento en {Delay}s.",
                notification.AttemptId, (int)delay.TotalSeconds);
        }
    }

    private TimeSpan CalculateBackoff(int attempts)
    {
        double seconds = Math.Min(5 * Math.Pow(2, attempts), PaymentsConfig.WebhookMaxDelaySeconds);
        return TimeSpan.FromSeconds(seconds);
    }
}
