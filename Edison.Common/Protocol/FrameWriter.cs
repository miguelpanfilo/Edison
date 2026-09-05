using System.Text;
using Edison.Common.Network;

namespace Edison.Common.Protocol;

public class FrameWriter
{
    private readonly NetworkHelper _network;

    public FrameWriter(NetworkHelper network)
    {
        _network = network;
    }

    public void Write(Message message)
    {
        byte[] dataBytes = Encoding.UTF8.GetBytes(message.Data);

        string frame = message.Header
                       + ((int)message.Cmd).ToString("D2")
                       + dataBytes.Length.ToString("D4");

        byte[] headerBytes = Encoding.UTF8.GetBytes(frame);

        _network.Send(headerBytes);
        _network.Send(dataBytes);
    }
}
