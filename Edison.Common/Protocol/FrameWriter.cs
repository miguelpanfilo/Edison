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
