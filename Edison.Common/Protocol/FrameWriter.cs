using System.Text;

namespace Edison.Common.Protocol;

public class FrameWriter
{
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
        await destination.WriteAsync(header, 0, header.Length, cancellationToken);
        await destination.WriteAsync(data, 0, data.Length, cancellationToken);
    }
}
