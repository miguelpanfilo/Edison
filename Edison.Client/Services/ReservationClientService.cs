using Edison.Client.Models;
using Edison.Client.Network;
using Edison.Common.Models;
using Edison.Common.Protocol;

namespace Edison.Client.Services;

public class ReservationClientService
{
    private readonly TcpClient _client;

    public ReservationClientService(TcpClient client)
    {
        _client = client;
    }

    public ReservationResult RequestReservation(string vehicleModelName)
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
            return new ReservationResult { Status = status };

        return new ReservationResult
        {
            Status = StatusCode.Ok,
            ReservationId = ReservationCodec.DecodeConfirmation(sr)
        };
    }

    public StatusCode CancelReservation(Guid reservationId)
    {
        Message response = _client.SendAndReceive(new Message
        {
            Header = "REQ",
            Cmd = CommandCode.CancelReservation,
            Data = ReservationCodec.EncodeCancellation(reservationId)
        });

        return (StatusCode)FieldDecoder.DecodeInt(new StringReader(response.Data));
    }

    public (StatusCode Status, List<ReservationDto>? Reservations) GetReservations()
    {
        Message response = _client.SendAndReceive(new Message
        {
            Header = "REQ",
            Cmd = CommandCode.GetReservations,
            Data = string.Empty
        });

        StringReader sr = new StringReader(response.Data);
        StatusCode status = (StatusCode)FieldDecoder.DecodeInt(sr);
        return status == StatusCode.Ok
            ? (status, ReservationCodec.DecodeReservationList(sr))
            : (status, null);
    }
}
