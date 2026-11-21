using System.Net;
using System.Net.Sockets;
using Edison.Server.Configuration;
using Edison.Server.Events;
using Edison.Server.Persistence;
using Edison.Server.Services;
using Edison.Server.Services.Interfaces;
using Edison.Server.Storage;
using Edison.Server.Storage.Interfaces;
using Edison.Server.Persistence.Interfaces;

namespace Edison.Server.Network;

public class TcpServer
{
    private readonly CatalogChangeNotifier _catalogNotifier;
    private int _clientCount;

    public TcpServer(CatalogChangeNotifier catalogNotifier)
    {
        _catalogNotifier = catalogNotifier;
    }

    public async Task StartAsync(int port, string imagesFolder, bool loadSampleData = false, CancellationToken cancellationToken = default)
    {
        using var sessionsCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        CancellationToken sessionToken = sessionsCancellation.Token;
        var db = new DatabaseConnection(ServerConfig.DbConnectionString);
        UserRepository userRepository = new UserRepository(db);
        IAuthService authService = new AuthService(userRepository);

        IOutboxRepository outboxRepository = new OutboxRepository(db);
        VehicleRepository vehicleRepository = new VehicleRepository(db, outboxRepository);
        IImageStorage imageStorage = new ImageStorage(imagesFolder);
        IVehicleService vehicleService = new VehicleService(vehicleRepository, imageStorage, _catalogNotifier);

        IReservationRepository reservationRepository = new ReservationRepository(db, outboxRepository);
        var receiptService = new ReceiptService(ServerConfig.ReceiptsFolder);
        var reservationService = new ReservationService(vehicleRepository, reservationRepository,
            ServerConfig.ReservationConfirmationSeconds, receiptService, _catalogNotifier);
        if (loadSampleData)
        {
            bool loaded = await SampleDataSeeder.LoadAsync(db, userRepository, vehicleRepository, reservationService);
            Console.WriteLine(loaded
                ? "Datos de prueba cargados: demo1, demo2, demo3, tres modelos y cuatro reservas."
                : "Carga de datos de prueba omitida: la base ya contiene datos.");
        }

        ISaleRepository saleRepository = new SaleRepository(db, outboxRepository);
        ISaleService saleService = new SaleService(saleRepository);

        IActivityRepository activityRepository = new ActivityRepository(db);
        IHistoryService historyService = new HistoryService(activityRepository);

        var outboxPublisher = new OutboxPublisher(outboxRepository, ServerConfig.RabbitHost, ServerConfig.RabbitPort,
            ServerConfig.RabbitUser, ServerConfig.RabbitPassword);

        using var listener = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        IPEndPoint endpoint = new IPEndPoint(IPAddress.Any, port);
        listener.Bind(endpoint);
        listener.Listen(10);

        Console.WriteLine($"Servidor escuchando en puerto {port}. Imágenes en '{Path.GetFullPath(imagesFolder)}'.");

        var sessions = new List<Task>();
        Task publisherTask = outboxPublisher.RunAsync(sessionToken);
        try
        {
            while (true)
            {
                Socket clientSocket = await listener.AcceptAsync(sessionToken);
                int clientId = Interlocked.Increment(ref _clientCount);
                var handler = new ClientHandler(clientSocket, clientId, authService, vehicleService,
                                                reservationService, historyService, imageStorage);
                sessions.RemoveAll(task => task.IsCompletedSuccessfully);
                sessions.Add(handler.HandleAsync(sessionToken));
            }
        }
        catch (OperationCanceledException) when (sessionToken.IsCancellationRequested)
        {
        }
        finally
        {
            listener.Close();
            sessionsCancellation.Cancel();
            try
            {
                await Task.WhenAll(sessions);
            }
            finally
            {
                await reservationService.StopAsync();
                await publisherTask;
            }
        }
    }
}
