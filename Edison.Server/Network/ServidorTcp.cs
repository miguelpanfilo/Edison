using System.Net;
using System.Net.Sockets;
using Edison.Server.Persistence;
using Edison.Server.Services;
using Edison.Server.Services.Interfaces;

namespace Edison.Server.Network;

public class ServidorTcp
{
    private Socket? _listener;
    private int _clientCount = 0;

    public void Start(int port)
    {
        UserRepository userRepository = new UserRepository();
        IAuthService authService = new AuthService(userRepository);

        _listener = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        IPEndPoint endpoint = new IPEndPoint(IPAddress.Any, port);
        _listener.Bind(endpoint);
        _listener.Listen(10);

        Console.WriteLine($"Servidor escuchando en puerto {port}.");

        while (true)
        {
            Socket clientSocket = _listener.Accept();
            int clientId = Interlocked.Increment(ref _clientCount);

            ClientHandler handler = new ClientHandler(clientSocket, clientId, authService);
            Thread thread = new Thread(handler.Handle);
            thread.Start();
        }
    }

    public void Stop()
    {
        _listener?.Close();
    }
}
