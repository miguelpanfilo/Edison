using System.Net;
using System.Net.Sockets;
using Edison.Server.Persistence;
using Edison.Server.Services;
using Edison.Server.Services.Interfaces;
using Edison.Server.Storage;
using Edison.Server.Storage.Interfaces;

namespace Edison.Server.Network;

public class ServidorTcp
{
    private Socket? _listener;
    private int _clientCount = 0;

    public void Start(int port, string carpetaImagenes)
    {
        UserRepository userRepository = new UserRepository();
        IAuthService authService = new AuthService(userRepository);

        VehiculoRepository vehiculoRepository = new VehiculoRepository();
        IVehiculoService vehiculoService = new VehiculoService(vehiculoRepository);
        IImagenStorage imagenStorage = new ImagenStorage(carpetaImagenes);

        _listener = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        IPEndPoint endpoint = new IPEndPoint(IPAddress.Any, port);
        _listener.Bind(endpoint);
        _listener.Listen(10);

        Console.WriteLine($"Servidor escuchando en puerto {port}. Imágenes en '{Path.GetFullPath(carpetaImagenes)}'.");

        while (true)
        {
            Socket clientSocket = _listener.Accept();
            int clientId = Interlocked.Increment(ref _clientCount);

            ClientHandler handler = new ClientHandler(clientSocket, clientId, authService, vehiculoService, imagenStorage);
            Thread thread = new Thread(handler.Handle);
            thread.Start();
        }
    }

    public void Stop()
    {
        _listener?.Close();
    }
}
