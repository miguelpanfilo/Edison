using Edison.Client.Network;
using Edison.Common.Models;
using Edison.Common.Protocol;

namespace Edison.Client.Services;

public class VehiculoClientService
{
    private readonly ClienteTcp _client;

    public VehiculoClientService(ClienteTcp client)
    {
        _client = client;
    }

    public StatusCode Add(VehiculoDto vehicle)
    {
        Message response = _client.SendAndReceive(new Message
        {
            Header = "REQ",
            Cmd = CommandCode.AddVehicle,
            Data = VehiculoCodec.EncodeAdd(vehicle)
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
            Data = VehiculoCodec.EncodeUploadImage(modelName, file.Extension, file.Length)
        });

        using (FileStream source = file.OpenRead())
        {
            _client.SendStream(source, file.Length);
        }

        return ReadStatus(_client.Receive());
    }

    public StatusCode Modificar(string modelName, VehiculoDto datos)
    {
        Message response = _client.SendAndReceive(new Message
        {
            Header = "REQ",
            Cmd = CommandCode.UpdateVehicle,
            Data = VehiculoCodec.EncodeModificar(modelName, datos)
        });

        return ReadStatus(response);
    }

    private static StatusCode ReadStatus(Message response)
    {
        return (StatusCode)FieldDecoder.DecodeInt(new StringReader(response.Data));
    }
}
