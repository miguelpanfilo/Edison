using System.Net;
using System.Net.Sockets;
using Edison.Server.Configuration;
using Edison.Server.Persistence;
using Edison.Server.Services;
using Edison.Server.Services.Interfaces;
using Edison.Server.Storage;
using Edison.Server.Storage.Interfaces;
using Edison.Server.Persistence.Interfaces;

namespace Edison.Server.Network;

public class TcpServer
{
    private Socket? _listener;
    private int _clientCount = 0;

    private readonly List<ClientHandler> _activeHandlers = new();
    private readonly object _lockHandlers = new();

    public void Start(int port, string imagesFolder, bool loadSampleData = false)
    {
        UserRepository userRepository = new UserRepository();
        IAuthService authService = new AuthService(userRepository);

        VehicleRepository vehicleRepository = new VehicleRepository();
        if (loadSampleData)
        {
            SampleDataSeeder.Load(userRepository, vehicleRepository);
            Console.WriteLine("Datos de prueba cargados: demo1, demo2, demo3 y tres modelos.");
        }
        IImageStorage imageStorage = new ImageStorage(imagesFolder);
        IVehicleService vehicleService = new VehicleService(vehicleRepository, imageStorage);

        IReservationRepository reservationRepository = new ReservationRepository();
        IReservationService reservationService = new ReservationService(vehicleRepository, reservationRepository, ServerConfig.ReservationConfirmationSeconds);

        IActivityRepository activityRepository = new ActivityRepository();
        IHistoryService historyService = new HistoryService(activityRepository);

        _listener = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        IPEndPoint endpoint = new IPEndPoint(IPAddress.Any, port);
        _listener.Bind(endpoint);
        _listener.Listen(10);

        Console.WriteLine($"Servidor escuchando en puerto {port}. Imágenes en '{Path.GetFullPath(imagesFolder)}'.");

        Thread acceptThread = new Thread(() => AcceptLoop(authService, vehicleService, reservationService, historyService, imageStorage));
        acceptThread.IsBackground = true;
        acceptThread.Start();
    }

    private void AcceptLoop(IAuthService authService, IVehicleService vehicleService,
                            IReservationService reservationService, IHistoryService historyService,
                            IImageStorage imageStorage)
    {
        while (true)
        {
            Socket clientSocket;
            try
            {
                clientSocket = _listener!.Accept();
            }
            catch (SocketException) { break; }
            catch (ObjectDisposedException) { break; }

            int clientId = Interlocked.Increment(ref _clientCount);

            ClientHandler? handler = null;
            handler = new ClientHandler(
                clientSocket, clientId, authService, vehicleService, reservationService, historyService, imageStorage,
                onDisconnect: () =>
                {
                    lock (_lockHandlers)
                        _activeHandlers.Remove(handler!);
                }
            );

            lock (_lockHandlers)
                _activeHandlers.Add(handler);

            Thread thread = new Thread(handler.Handle) { IsBackground = true };
            thread.Start();
        }
    }

    public void Stop()
    {
        _listener?.Close();
    }

    public void ShutdownAll()
    {
        List<ClientHandler> snapshot;
        lock (_lockHandlers)
            snapshot = new List<ClientHandler>(_activeHandlers);

        foreach (ClientHandler handler in snapshot)
            handler.RequestDisconnect();
    }
}
