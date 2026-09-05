using System.Text;
using Edison.Common.Network;

namespace Edison.Common.Protocol;

public class FrameReader
{
    private readonly NetworkHelper _network;

    public FrameReader(NetworkHelper network)
    {
        _network = network;
    }

    public Message Read()
    {
        byte[] fixedHeader = _network.Receive(9);
        string decoded = Encoding.UTF8.GetString(fixedHeader);

        string header = decoded.Substring(0, 3);
        int cmdValue  = int.Parse(decoded.Substring(3, 2));
        int dataLength = int.Parse(decoded.Substring(5, 4));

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
