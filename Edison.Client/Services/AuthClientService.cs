using Edison.Client.Network;
using Edison.Common.Protocol;

namespace Edison.Client.Services;

public class AuthClientService
{
    private readonly TcpClient _client;

    public AuthClientService(TcpClient client)
    {
        _client = client;
    }

    public StatusCode Register(string username, string password)
    {
        Message response = _client.SendAndReceive(new Message
        {
            Header = "REQ",
            Cmd = CommandCode.RegisterUser,
            Data = FieldEncoder.EncodeText(username) + FieldEncoder.EncodeText(password)
        });

        return ReadStatus(response);
    }

    public StatusCode Login(string username, string password)
    {
        Message response = _client.SendAndReceive(new Message
        {
            Header = "REQ",
            Cmd = CommandCode.Login,
            Data = FieldEncoder.EncodeText(username) + FieldEncoder.EncodeText(password)
        });

        return ReadStatus(response);
    }

    public StatusCode Logout()
    {
        Message response = _client.SendAndReceive(new Message
        {
            Header = "REQ",
            Cmd = CommandCode.Logout,
            Data = string.Empty
        });

        return ReadStatus(response);
    }

    private static StatusCode ReadStatus(Message response)
    {
        return (StatusCode)FieldDecoder.DecodeInt(new StringReader(response.Data));
    }
}
