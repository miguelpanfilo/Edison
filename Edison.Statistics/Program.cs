using System.Runtime.InteropServices;
using Edison.Common.Events;
using Edison.Messaging;
using Edison.Statistics.Configuration;
using Edison.Statistics.Grpc;
using Edison.Statistics.Messaging;
using Edison.Statistics.Persistence;
using Edison.Statistics.Projections;
using Edison.Statistics.Snapshot;
using Grpc.Core;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using RabbitMQ.Client;

TimeSpan retryDelay = TimeSpan.FromSeconds(5);
bool storeFailed = false;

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

    StatisticsChangeNotifier notifier = new StatisticsChangeNotifier();
    notifier.Changed += change => Console.WriteLine(
        $"Evento {change.EventType} aplicado. {change.Model.ModelName}: {change.Model.ConfirmedReservations} confirmadas, " +
        $"{change.Model.Sales} ventas, facturado {change.Model.Revenue}. Total: {change.General.ConfirmedReservations} confirmadas, " +
        $"{change.General.TotalSales} ventas, facturado {change.General.TotalRevenue}.");

    StatisticsEventHandler handler = new StatisticsEventHandler(store, notifier, () =>
    {
        storeFailed = true;
        shutdown.Cancel();
    });
    string host = StatisticsConfig.RabbitHost;
    int port = StatisticsConfig.RabbitPort;
    string user = StatisticsConfig.RabbitUser;
    string password = StatisticsConfig.RabbitPassword;
    var vehicles = new EventConsumer<VehicleEventPayload>(host, port, user, password,
        StatisticsQueues.Vehicles, "edison-estadisticas-vehiculos", handler.HandleVehicleAsync);
    var reservations = new EventConsumer<ReservationEventPayload>(host, port, user, password,
        StatisticsQueues.Reservations, "edison-estadisticas-reservas", handler.HandleReservationAsync);
    var sales = new EventConsumer<SaleEventPayload>(host, port, user, password,
        StatisticsQueues.Sales, "edison-estadisticas-ventas", handler.HandleSaleAsync);

    WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
    builder.WebHost.ConfigureKestrel(opts =>
        opts.ListenAnyIP(StatisticsConfig.GrpcPort, listen => listen.Protocols = HttpProtocols.Http2));
    builder.Logging.SetMinimumLevel(LogLevel.Warning);
    builder.Services.AddSingleton(store);
    builder.Services.AddSingleton(notifier);
    builder.Services.AddGrpc();
    await using WebApplication app = builder.Build();
    app.MapGrpcService<StatisticsGrpcService>();

    try
    {
        await app.StartAsync(shutdown.Token);
    }
    catch (IOException ex)
    {
        Console.Error.WriteLine($"Error: no se pudo abrir el puerto gRPC {StatisticsConfig.GrpcPort}: {ex.Message.TrimEnd('.')}.");
        Environment.ExitCode = 1;
        return;
    }
    Console.WriteLine($"gRPC de estadísticas escuchando en http://0.0.0.0:{StatisticsConfig.GrpcPort}.");

    Console.WriteLine("Servidor de estadísticas listo. Ctrl+C para cerrar.");
    try
    {
        await Task.WhenAll(
            vehicles.RunAsync(shutdown.Token),
            reservations.RunAsync(shutdown.Token),
            sales.RunAsync(shutdown.Token));
    }
    finally
    {
        await app.StopAsync();
    }
}
catch (Exception ex) when (ex is OperationCanceledException or RpcException && shutdown.IsCancellationRequested)
{
}
if (storeFailed)
    Environment.ExitCode = 1;
Console.WriteLine("Servidor de estadísticas cerrado.");

void Stop(PosixSignalContext context)
{
    context.Cancel = true;
    shutdown.Cancel();
}

static string Summary(StatisticsState state) =>
    $"Snapshot del {state.SnapshotTakenAt.ToLocalTime():yyyy-MM-dd HH:mm:ss}: {state.Vehicles.Count} vehículos, " +
    $"{state.Reservations.Count} reservas, {state.Sales.Count} ventas, {state.ProcessedEventIds.Count} eventos procesados.";
