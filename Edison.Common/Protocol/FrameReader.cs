using System.Text;

namespace Edison.Common.Protocol;

public class FrameReader
{
    public static async Task<Message> ReadAsync(Stream source, CancellationToken cancellationToken = default)
    {
        byte[] header = new byte[7];
        await ReadBytesAsync(source, header, cancellationToken);
        int dataLength = (header[5] << 8) | header[6];
        byte[] data = new byte[dataLength];
        await ReadBytesAsync(source, data, cancellationToken);

        return new Message
        {
            Header = Encoding.UTF8.GetString(header, 0, 3),
            Cmd = (CommandCode)int.Parse(Encoding.ASCII.GetString(header, 3, 2)),
            DataLength = dataLength,
            Data = Encoding.UTF8.GetString(data)
        };
    }

    private static async Task ReadBytesAsync(Stream source, byte[] buffer, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        int offset = 0;
        while (offset < buffer.Length)
        {
            int received = await source.ReadAsync(buffer, offset, buffer.Length - offset, cancellationToken);
            if (received == 0)
                throw new EndOfStreamException("La conexión terminó antes de completar la trama.");

            offset += received;
        }
    }
}
