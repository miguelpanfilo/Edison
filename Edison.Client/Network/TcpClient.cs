using System.Net;
using System.Net.Sockets;
using Edison.Common.Network;
using Edison.Common.Protocol;

namespace Edison.Client.Network;

public class TcpClient
{
    private Socket? _socket;
    private NetworkHelper? _network;
    private FrameWriter? _writer;
    private FrameReader? _reader;

    public void Connect(string ip, int port)
    {
        _socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        IPAddress address = Dns.GetHostAddresses(ip).First(a => a.AddressFamily == AddressFamily.InterNetwork);
        IPEndPoint endpoint = new IPEndPoint(address, port);
        _socket.Connect(endpoint);

        _network = new NetworkHelper(_socket);
        _writer = new FrameWriter(_network);
        _reader = new FrameReader(_network);
    }

    public Message SendAndReceive(Message request)
    {
        Send(request);
        return Receive();
    }

    public void Send(Message request)
    {
        _writer!.Write(request);
    }

    public Message Receive()
    {
        return _reader!.Read();
    }

    public void SendStream(Stream source, long totalLength)
    {
        FileTransfer.Send(_network!, source, totalLength);
    }

    public void ReceiveStream(Stream destination, long totalLength)
    {
        FileTransfer.Receive(_network!, destination, totalLength);
    }

    public void Disconnect()
    {
        _socket?.Shutdown(SocketShutdown.Both);
        _socket?.Close();
    }
}
