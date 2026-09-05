using System.Net.Sockets;
using Edison.Common.Network;
using Edison.Common.Protocol;

namespace Edison.Server.Network;

public class ClientHandler
{
    private readonly Socket _socket;
    private readonly int _clientId;

    public ClientHandler(Socket socket, int clientId)
    {
        _socket = socket;
        _clientId = clientId;
    }

    public void Handle()
    {
        Console.WriteLine($"Client #{_clientId} connected.");
        NetworkHelper network = new NetworkHelper(_socket);
        FrameReader reader = new FrameReader(network);
        FrameWriter writer = new FrameWriter(network);
        bool connected = true;

        while (connected)
        {
            try
            {
                Message request = reader.Read();
                Console.WriteLine($"Client #{_clientId} sent CMD: {request.Cmd}");

                Message response = new Message
                {
                    Header = "RES",
                    Cmd    = request.Cmd,
                    Data   = "pong"
                };

                writer.Write(response);
            }
            catch (SocketException)
            {
                connected = false;
            }
        }

        Console.WriteLine($"Client #{_clientId} disconnected.");
        network.Disconnect();
    }
}
