using Edison.Payments.Grpc;
using Edison.Payments.Persistence.Interfaces;

namespace Edison.Payments.Recovery;

public class PendingAttemptsRecoveryService : BackgroundService
{
    private static readonly TimeSpan InitialDelay = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

    private readonly IPaymentRepository _repository;
    private readonly PaymentsGrpcClient _grpcClient;
    private readonly ILogger<PendingAttemptsRecoveryService> _logger;

    public PendingAttemptsRecoveryService(
        IPaymentRepository repository,
        PaymentsGrpcClient grpcClient,
        ILogger<PendingAttemptsRecoveryService> logger)
    {
        _repository = repository;
        _grpcClient = grpcClient;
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
                InitiatePaymentResult grpcResult = await _grpcClient.InitiatePaymentAsync(
                    attempt.AttemptId, attempt.ReservationId, attempt.RequestingUsername, cancellationToken);

                PaymentState finalState;
                PendingActionType? pendingAction;
                int authorizedAmount;

                if (!grpcResult.Authorized)
                {
                    finalState = PaymentState.AuthorizationDenied;
                    pendingAction = null;
                    authorizedAmount = 0;
                }
                else if (attempt.ChosenOutcome == ChosenOutcome.Rejected)
                {
                    finalState = PaymentState.Rejected;
                    pendingAction = PendingActionType.Release;
                    authorizedAmount = grpcResult.Amount;
                }
                else
                {
                    finalState = PaymentState.Accredited;
                    pendingAction = PendingActionType.Webhook;
                    authorizedAmount = grpcResult.Amount;
                }

                await _repository.ProcessAsync(attempt.AttemptId, finalState, authorizedAmount, pendingAction);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Error al retomar intento {AttemptId}. Se reintenta en el próximo ciclo.", attempt.AttemptId);
            }
        }
    }
}
