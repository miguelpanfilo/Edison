using Edison.Client.Network;
using Edison.Common.Models;
using Edison.Common.Protocol;

namespace Edison.Client.Services;

public class VehicleClientService
{
    private readonly ClienteTcp _client;

    public VehicleClientService(ClienteTcp client)
    {
        _client = client;
    }

    public StatusCode Add(VehicleDto vehicle)
    {
        Message response = _client.SendAndReceive(new Message
        {
            Header = "REQ",
            Cmd = CommandCode.AddVehicle,
            Data = VehicleCodec.EncodeAdd(vehicle)
        });

        return ReadStatus(response);
    }

    public StatusCode UploadImage(string modelName, string imagePath)
    {
        FileInfo file = new FileInfo(imagePath);

        _client.Send(new Message
        {
            Header = "REQ",
            Cmd = CommandCode.UploadImage,
            Data = VehicleCodec.EncodeUploadImage(modelName, file.Extension, file.Length)
        });

        using (FileStream source = file.OpenRead())
        {
            _client.SendStream(source, file.Length);
        }

        return ReadStatus(_client.Receive());
    }

    public StatusCode Update(string modelName, VehicleDto data)
    {
        Message response = _client.SendAndReceive(new Message
        {
            Header = "REQ",
            Cmd = CommandCode.UpdateVehicle,
            Data = VehicleCodec.EncodeUpdate(modelName, data)
        });

        return ReadStatus(response);
    }

    public StatusCode Delete(string modelName)
    {
        Message response = _client.SendAndReceive(new Message
        {
            Header = "REQ",
            Cmd = CommandCode.DeleteVehicle,
            Data = VehicleCodec.EncodeDelete(modelName)
        });

        return ReadStatus(response);
    }

    private static StatusCode ReadStatus(Message response)
    {
        return (StatusCode)FieldDecoder.DecodeInt(new StringReader(response.Data));
    }
}
