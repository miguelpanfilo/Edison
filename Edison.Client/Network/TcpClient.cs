using System.Net;
using System.Net.Sockets;
using Edison.Common.Network;
using Edison.Common.Protocol;

namespace Edison.Client.Network;

public class TcpClient
{
    private Socket? _socket;
    private NetworkStream? _stream;

    public async Task ConnectAsync(string ip, int port)
    {
        _socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        IPAddress address = (await Dns.GetHostAddressesAsync(ip)).First(a => a.AddressFamily == AddressFamily.InterNetwork);
        IPEndPoint endpoint = new IPEndPoint(address, port);
        await _socket.ConnectAsync(endpoint);

        _stream = new NetworkStream(_socket, ownsSocket: false);
    }

    public async Task<Message> SendAndReceiveAsync(Message request)
    {
        await SendAsync(request);
        return await ReceiveAsync();
    }

    public Task SendAsync(Message request)
    {
        return FrameWriter.WriteAsync(_stream!, request);
    }

    public Task<Message> ReceiveAsync()
    {
        return FrameReader.ReadAsync(_stream!);
    }

    public Task SendStreamAsync(Stream source, long totalLength)
    {
        return FileTransfer.SendAsync(_stream!, source, totalLength);
    }

    public Task ReceiveStreamAsync(Stream destination, long totalLength)
    {
        return FileTransfer.ReceiveAsync(_stream!, destination, totalLength);
    }

    public void Disconnect()
    {
        try
        {
            _socket?.Shutdown(SocketShutdown.Both);
        }
        catch (SocketException)
        {
            // El socket ya estaba desconectado: el servidor se cayó o la conexión nunca se abrió.
        }
        _stream?.Dispose();
        _socket?.Close();
    }
}
