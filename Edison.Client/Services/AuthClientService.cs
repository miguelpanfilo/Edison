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

    public async Task<StatusCode> RegisterAsync(string username, string password)
    {
        Message response = await _client.SendAndReceiveAsync(new Message
        {
            Header = "REQ",
            Cmd = CommandCode.RegisterUser,
            Data = FieldEncoder.EncodeText(username) + FieldEncoder.EncodeText(password)
        });

        return ReadStatus(response);
    }

    public async Task<StatusCode> LoginAsync(string username, string password)
    {
        Message response = await _client.SendAndReceiveAsync(new Message
        {
            Header = "REQ",
            Cmd = CommandCode.Login,
            Data = FieldEncoder.EncodeText(username) + FieldEncoder.EncodeText(password)
        });

        return ReadStatus(response);
    }

    public async Task<StatusCode> LogoutAsync()
    {
        Message response = await _client.SendAndReceiveAsync(new Message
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
