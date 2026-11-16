using Edison.Payments.Persistence.Interfaces;
using Edison.Payments.Processing;
using Grpc.Core;

namespace Edison.Payments.Recovery;

public class PendingAttemptsRecoveryService : BackgroundService
{
    private static readonly TimeSpan InitialDelay = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

    private readonly IPaymentRepository _repository;
    private readonly PaymentProcessor _processor;
    private readonly ILogger<PendingAttemptsRecoveryService> _logger;

    public PendingAttemptsRecoveryService(
        IPaymentRepository repository,
        PaymentProcessor processor,
        ILogger<PendingAttemptsRecoveryService> logger)
    {
        _repository = repository;
        _processor = processor;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(InitialDelay, stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            await RetryPendingAttemptsAsync(stoppingToken);
            await Task.Delay(Interval, stoppingToken);
        }
    }

    private async Task RetryPendingAttemptsAsync(CancellationToken cancellationToken)
    {
        IEnumerable<PaymentAttemptDto> pending;
        try
        {
            pending = await _repository.GetPendingWithChosenOutcomeAsync();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Error al leer intentos pendientes de recuperación. Se reintenta en el próximo ciclo.");
            return;
        }

        foreach (PaymentAttemptDto attempt in pending)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            try
            {
                ProcessAttemptResult result = await _processor.AuthorizeAndProcessAsync(
                    attempt, attempt.ChosenOutcome!.Value, cancellationToken);

                if (result.Code == ProcessAttemptResultCode.Processed)
                    _logger.LogInformation("Intento {AttemptId} retomado: {State}.", attempt.AttemptId, result.Attempt!.State);
            }
            catch (Exception) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            catch (RpcException ex)
            {
                _logger.LogWarning("No se pudo retomar el intento {AttemptId}: {StatusCode} - {Detail} Se reintenta en el próximo ciclo.",
                    attempt.AttemptId, ex.StatusCode, ex.Status.Detail);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al retomar intento {AttemptId}. Se reintenta en el próximo ciclo.", attempt.AttemptId);
            }
        }
    }
}
