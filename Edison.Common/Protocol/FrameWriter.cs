using System.Text;
using Edison.Common.Network;

namespace Edison.Common.Protocol;

public class FrameWriter
{
    // El llamador conserva la propiedad del stream y serializa las escrituras.
    public static async Task WriteAsync(Stream destination, Message message, CancellationToken cancellationToken = default)
    {
        byte[] data = Encoding.UTF8.GetBytes(message.Data);
        if (data.Length > ushort.MaxValue)
            throw new ArgumentException("Los datos exceden los 65535 bytes del protocolo.", nameof(message));

        byte[] prefix = Encoding.UTF8.GetBytes(message.Header + ((int)message.Cmd).ToString("D2"));
        if (Encoding.UTF8.GetByteCount(message.Header) != 3 || (int)message.Cmd is < 0 or > 99)
            throw new ArgumentException("La cabecera debe ocupar 3 bytes y el comando estar entre 00 y 99.", nameof(message));

        byte[] header = new byte[7];
        prefix.CopyTo(header, 0);
        header[5] = (byte)(data.Length >> 8);
        header[6] = (byte)data.Length;
        await destination.WriteAsync(header.AsMemory(), cancellationToken);
        await destination.WriteAsync(data.AsMemory(), cancellationToken);
    }

    private readonly NetworkHelper _network;

    public FrameWriter(NetworkHelper network)
    {
        _network = network;
    }

    public void Write(Message message)
    {
        byte[] dataBytes = Encoding.UTF8.GetBytes(message.Data);

        string prefix = message.Header + ((int)message.Cmd).ToString("D2");
        byte[] prefixBytes = Encoding.UTF8.GetBytes(prefix);

        byte[] largoBytes = new byte[2];
        largoBytes[0] = (byte)(dataBytes.Length >> 8);
        largoBytes[1] = (byte)(dataBytes.Length & 0xFF);

        _network.Send(prefixBytes);
        _network.Send(largoBytes);
        _network.Send(dataBytes);
    }
}
