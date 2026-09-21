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

    public void Start(int port, string imagesFolder)
    {
        UserRepository userRepository = new UserRepository();
        IAuthService authService = new AuthService(userRepository);

        VehicleRepository vehicleRepository = new VehicleRepository();
        IImageStorage imageStorage = new ImageStorage(imagesFolder);
        IVehicleService vehicleService = new VehicleService(vehicleRepository, imageStorage);

        IReservationRepository reservationRepository = new ReservationRepository();
        IReservationService reservationService = new ReservationService(vehicleRepository, reservationRepository, ServerConfig.ReservationConfirmationSeconds);

        _listener = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        IPEndPoint endpoint = new IPEndPoint(IPAddress.Any, port);
        _listener.Bind(endpoint);
        _listener.Listen(10);

        Console.WriteLine($"Servidor escuchando en puerto {port}. Imágenes en '{Path.GetFullPath(imagesFolder)}'.");

        while (true)
        {
            Socket clientSocket = _listener.Accept();
            int clientId = Interlocked.Increment(ref _clientCount);

            ClientHandler handler = new ClientHandler(clientSocket, clientId, authService, vehicleService, reservationService, imageStorage);
            Thread thread = new Thread(handler.Handle);
            thread.Start();
        }
    }

    public void Stop()
    {
        _listener?.Close();
    }
}
