using System.Runtime.InteropServices;
using Edison.Statistics.Configuration;
using Edison.Statistics.Messaging;
using Edison.Statistics.Persistence;
using Edison.Statistics.Snapshot;
using Grpc.Core;
using RabbitMQ.Client;

TimeSpan retryDelay = TimeSpan.FromSeconds(5);

using CancellationTokenSource shutdown = new CancellationTokenSource();
using PosixSignalRegistration sigint = PosixSignalRegistration.Create(PosixSignal.SIGINT, Stop);
using PosixSignalRegistration sigterm = PosixSignalRegistration.Create(PosixSignal.SIGTERM, Stop);

ConnectionFactory rabbitFactory = new ConnectionFactory
{
    HostName = StatisticsConfig.RabbitHost,
    Port = StatisticsConfig.RabbitPort,
    UserName = StatisticsConfig.RabbitUser,
    Password = StatisticsConfig.RabbitPassword,
    ClientProvidedName = "edison-estadisticas",
    AutomaticRecoveryEnabled = false
};
JsonStatisticsStore store = new JsonStatisticsStore(StatisticsConfig.StateFile);
SnapshotClient snapshotClient = new SnapshotClient(StatisticsConfig.MainServerGrpcUrl, StatisticsConfig.InternalApiKey);

try
{
    while (true)
    {
        try
        {
            await StatisticsQueues.DeclareAsync(rabbitFactory, shutdown.Token);
            Console.WriteLine("Colas de estadísticas declaradas.");
            break;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Console.WriteLine($"Sin conexión a RabbitMQ: {ex.Message.TrimEnd('.')}. Reintento en {retryDelay.TotalSeconds} s.");
        }
        await Task.Delay(retryDelay, shutdown.Token);
    }

    StatisticsState? state;
    try
    {
        state = await store.LoadAsync();
    }
    catch (StatisticsStoreException ex)
    {
        Console.Error.WriteLine($"Error: {ex.Message}");
        Console.Error.WriteLine("No se consumen eventos: los mensajes pendientes quedan en las colas sin confirmar.");
        if (ex.IsCorrupted)
            Console.Error.WriteLine("Para reconstruir el estado desde el principal, ver la sección \"Reconstrucción del estado de estadísticas\" del README.");
        else
            Console.Error.WriteLine("El archivo no se modificó. Revise los permisos de la ruta (EDISON_ESTADISTICAS_ARCHIVO) y reinicie el servicio.");
        Environment.ExitCode = 1;
        return;
    }

    if (state != null)
    {
        Console.WriteLine($"Estado recuperado de '{store.FilePath}' sin pedir snapshot. {Summary(state)}");
    }
    else
    {
        Console.WriteLine($"No existe '{store.FilePath}'. Se pide el snapshot al principal ({StatisticsConfig.MainServerGrpcUrl}).");
        while (true)
        {
            try
            {
                state = await snapshotClient.GetInitialStateAsync(shutdown.Token);
                break;
            }
            catch (RpcException ex) when (ex.StatusCode == StatusCode.Unauthenticated)
            {
                Console.Error.WriteLine("Error: el principal rechazó la clave interna (EDISON_CLAVE_INTERNA).");
                Environment.ExitCode = 1;
                return;
            }
            catch (RpcException ex) when (!shutdown.IsCancellationRequested)
            {
                Console.WriteLine($"No se pudo obtener el snapshot ({ex.StatusCode}): {ex.Status.Detail.TrimEnd('.')}. Reintento en {retryDelay.TotalSeconds} s.");
            }
            catch (InvalidOperationException ex)
            {
                Console.Error.WriteLine($"Error: {ex.Message}");
                Environment.ExitCode = 1;
                return;
            }
            await Task.Delay(retryDelay, shutdown.Token);
        }

        try
        {
            await store.InitializeAsync(state);
        }
        catch (StatisticsStoreException ex)
        {
            Console.Error.WriteLine($"Error: {ex.Message}");
            Console.Error.WriteLine("No se consumen eventos sin un estado inicial guardado.");
            Environment.ExitCode = 1;
            return;
        }
        Console.WriteLine($"Estado inicial guardado en '{store.FilePath}'. {Summary(state)}");
    }

    // The initial state is on disk: only now can pending events be processed.
    Console.WriteLine("Servidor de estadísticas listo. Ctrl+C para cerrar.");
    await Task.Delay(Timeout.Infinite, shutdown.Token);
}
catch (Exception ex) when (ex is OperationCanceledException or RpcException && shutdown.IsCancellationRequested)
{
}
Console.WriteLine("Servidor de estadísticas cerrado.");

void Stop(PosixSignalContext context)
{
    context.Cancel = true;
    shutdown.Cancel();
}

static string Summary(StatisticsState state) =>
    $"Snapshot del {state.SnapshotTakenAt.ToLocalTime():yyyy-MM-dd HH:mm:ss}: {state.Vehicles.Count} vehículos, " +
    $"{state.Reservations.Count} reservas, {state.Sales.Count} ventas, {state.ProcessedEventIds.Count} eventos procesados.";
