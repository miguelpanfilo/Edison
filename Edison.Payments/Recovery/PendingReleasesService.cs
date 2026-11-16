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

    public PendingReleasesService(IPaymentRepository repository, PaymentsGrpcClient grpcClient)
    {
        _repository = repository;
        _grpcClient = grpcClient;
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
        IEnumerable<PendingReleaseDto> releases = await _repository.GetPendingReleasesAsync();

        foreach (PendingReleaseDto release in releases)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            try
            {
                ReleaseAttemptResult result = await _grpcClient.ReleaseAttemptAsync(
                    release.AttemptId, release.ReservationId, cancellationToken);

                if (result.Released)
                    await _repository.DeletePendingActionAsync(release.ActionId);
            }
            catch (RpcException)
            {
                // Error de conectividad: se reintenta en el próximo ciclo
            }
        }
    }
}
