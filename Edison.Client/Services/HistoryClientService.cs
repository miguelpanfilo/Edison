using Edison.Client.Network;
using Edison.Common.Models;
using Edison.Common.Protocol;

namespace Edison.Client.Services;

public class HistoryClientService
{
    private readonly TcpClient _client;

    public HistoryClientService(TcpClient client)
    {
        _client = client;
    }

    public async Task<(StatusCode Status, List<ActivityDto>? Activities)> GetHistoryAsync()
    {
        Message response = await _client.SendAndReceiveAsync(new Message
        {
            Header = "REQ",
            Cmd = CommandCode.GetHistory,
            Data = string.Empty
        });

        StringReader sr = new StringReader(response.Data);
        StatusCode status = (StatusCode)FieldDecoder.DecodeInt(sr);

        if (status != StatusCode.Ok)
            return (status, null);

        return (StatusCode.Ok, ActivityCodec.DecodeActivityList(sr));
    }
}
