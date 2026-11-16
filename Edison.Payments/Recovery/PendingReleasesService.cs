using Edison.Payments.Grpc;
using Edison.Payments.Persistence.Interfaces;
using Grpc.Core;

namespace Edison.Payments.Recovery;

public class PendingReleasesService : BackgroundService
{
    private static readonly TimeSpan InitialDelay = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(15);

    private readonly IPaymentRepository _repository;
    private readonly PaymentsGrpcClient _grpcClient;
    private readonly ILogger<PendingReleasesService> _logger;

    public PendingReleasesService(
        IPaymentRepository repository,
        PaymentsGrpcClient grpcClient,
        ILogger<PendingReleasesService> logger)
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
            await ProcessPendingReleasesAsync(stoppingToken);
            await Task.Delay(Interval, stoppingToken);
        }
    }

    private async Task ProcessPendingReleasesAsync(CancellationToken cancellationToken)
    {
        IEnumerable<PendingReleaseDto> releases;
        try
        {
            releases = await _repository.GetPendingReleasesAsync();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Error al leer liberaciones pendientes. Se reintenta en el próximo ciclo.");
            return;
        }

        foreach (PendingReleaseDto release in releases)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            try
            {
                ReleaseAttemptResult result = await _grpcClient.ReleaseAttemptAsync(
                    release.AttemptId, release.ReservationId, cancellationToken);

                if (result.Released)
                {
                    await _repository.DeletePendingActionAsync(release.ActionId);
                    _logger.LogInformation("Intento {AttemptId} liberado en el principal.", release.AttemptId);
                }
                else
                {
                    _logger.LogWarning("El principal no liberó el intento {AttemptId}: {Code} - {Message} La liberación sigue pendiente.",
                        release.AttemptId, result.Code, result.Message);
                }
            }
            catch (Exception) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            catch (RpcException ex)
            {
                _logger.LogWarning("No se pudo liberar el intento {AttemptId}: {StatusCode} - {Detail} Se reintenta en el próximo ciclo.",
                    release.AttemptId, ex.StatusCode, ex.Status.Detail);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al procesar liberación para intento {AttemptId}. Se reintenta en el próximo ciclo.", release.AttemptId);
            }
        }
    }
}
