using System.Net;
using System.Net.Sockets;
using Edison.Common.Network;
using Edison.Common.Protocol;

namespace Edison.Client.Network;

public class ClienteTcp
{
    private Socket? _socket;
    private NetworkHelper? _network;
    private FrameWriter? _writer;
    private FrameReader? _reader;

    public void Connect(string ip, int port)
    {
        _socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        IPEndPoint endpoint = new IPEndPoint(IPAddress.Parse(ip), port);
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

    // Envía bytes crudos por fuera del framing, a continuación de la última trama.
    // Se usa para el cuerpo de una imagen: el largo ya viajó en la trama anterior.
    public void SendStream(Stream origen, long largoTotal)
    {
        FileTransfer.Send(_network!, origen, largoTotal);
    }

    public void Disconnect()
    {
        _socket?.Shutdown(SocketShutdown.Both);
        _socket?.Close();
    }
}
