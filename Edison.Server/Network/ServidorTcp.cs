using System.Net;
using System.Net.Sockets;

namespace Edison.Server.Network;

public class ServidorTcp
{
    private Socket? _listener;
    private int _clientCount = 0;

    public void Start(int port)
    {
        _listener = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        IPEndPoint endpoint = new IPEndPoint(IPAddress.Any, port);
        _listener.Bind(endpoint);
        _listener.Listen(10);

        Console.WriteLine($"Server listening on port {port}.");

        while (true)
        {
            Socket clientSocket = _listener.Accept();
            int clientId = Interlocked.Increment(ref _clientCount);

            ClientHandler handler = new ClientHandler(clientSocket, clientId);
            Thread thread = new Thread(handler.Handle);
            thread.Start();
        }
    }

    public void Stop()
    {
        _listener?.Close();
    }
}
