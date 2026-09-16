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

    public StatusCode Alta(VehiculoDto vehiculo)
    {
        Message response = _client.SendAndReceive(new Message
        {
            Header = "REQ",
            Cmd = CommandCode.AddVehicle,
            Data = VehiculoCodec.EncodeAlta(vehiculo)
        });

        return LeerStatus(response);
    }

    public StatusCode SubirImagen(string nombreModelo, string rutaImagen)
    {
        FileInfo archivo = new FileInfo(rutaImagen);

        _client.Send(new Message
        {
            Header = "REQ",
            Cmd = CommandCode.UploadImage,
            Data = VehiculoCodec.EncodeSubidaImagen(nombreModelo, archivo.Extension, archivo.Length)
        });

        using (FileStream origen = archivo.OpenRead())
        {
            _client.SendStream(origen, archivo.Length);
        }

        return LeerStatus(_client.Receive());
    }

    public StatusCode Modificar(string nombreModelo, VehiculoDto datos)
    {
        Message response = _client.SendAndReceive(new Message
        {
            Header = "REQ",
            Cmd = CommandCode.UpdateVehicle,
            Data = VehiculoCodec.EncodeModificar(nombreModelo, datos)
        });

        return LeerStatus(response);
    }

    private static StatusCode LeerStatus(Message response)
    {
        return (StatusCode)FieldDecoder.DecodeInt(new StringReader(response.Data));
    }
}
