using Edison.Client.Network;
using Edison.Common.Protocol;

namespace Edison.Client.Services;

public class ReservationClientService
{
    private readonly TcpClient _client;

    public ReservationClientService(TcpClient client)
    {
        _client = client;
    }

    public (StatusCode Status, Guid? ReservationId) RequestReservation(string vehicleModelName)
    {
        Message response = _client.SendAndReceive(new Message
        {
            Header = "REQ",
            Cmd = CommandCode.RequestReservation,
            Data = ReservationCodec.EncodeRequest(vehicleModelName)
        });

        StringReader sr = new StringReader(response.Data);
        StatusCode status = (StatusCode)FieldDecoder.DecodeInt(sr);

        if (status != StatusCode.Ok)
            return (status, null);

        Guid reservationId = ReservationCodec.DecodeConfirmation(sr);
        return (StatusCode.Ok, reservationId);
    }
}
