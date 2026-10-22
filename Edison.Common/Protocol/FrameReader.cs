using System.Text;
using Edison.Common.Network;

namespace Edison.Common.Protocol;

public class FrameReader
{
    public static async Task<Message> ReadAsync(Stream source, CancellationToken cancellationToken = default)
    {
        byte[] header = new byte[7];
        await source.ReadExactlyAsync(header.AsMemory(), cancellationToken);
        int dataLength = (header[5] << 8) | header[6];
        byte[] data = new byte[dataLength];
        await source.ReadExactlyAsync(data.AsMemory(), cancellationToken);

        return new Message
        {
            Header = Encoding.UTF8.GetString(header, 0, 3),
            Cmd = (CommandCode)int.Parse(Encoding.ASCII.GetString(header, 3, 2)),
            DataLength = dataLength,
            Data = Encoding.UTF8.GetString(data)
        };
    }

    private readonly NetworkHelper _network;

    public FrameReader(NetworkHelper network)
    {
        _network = network;
    }

    public Message Read()
    {
        byte[] prefixBytes = _network.Receive(5);
        string prefix = Encoding.UTF8.GetString(prefixBytes);

        string header = prefix.Substring(0, 3);
        int cmdValue  = int.Parse(prefix.Substring(3, 2));

        byte[] largoBytes = _network.Receive(2);
        int dataLength = (largoBytes[0] << 8) | largoBytes[1];

        string data = string.Empty;
        if (dataLength > 0)
        {
            byte[] dataBytes = _network.Receive(dataLength);
            data = Encoding.UTF8.GetString(dataBytes);
        }

        return new Message
        {
            Header     = header,
            Cmd        = (CommandCode)cmdValue,
            DataLength = dataLength,
            Data       = data
        };
    }
}
