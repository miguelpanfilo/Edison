using Edison.Client.Network;
using Edison.Common.Models;
using Edison.Common.Protocol;
using System.Collections.Generic;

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

    public StatusCode Filtrar(FiltroVehiculo filtro, out List<VehiculoDto> vehiculos)
    {
        vehiculos = new List<VehiculoDto>();

        Message response = _client.SendAndReceive(new Message
        {
            Header = "REQ",
            Cmd = CommandCode.ListVehicles,
            Data = VehiculoCodec.EncodeFiltro(filtro)
        });

        StringReader reader = new StringReader(response.Data);
        StatusCode status = (StatusCode)FieldDecoder.DecodeInt(reader);
        if (status != StatusCode.Ok)
            return status;

        vehiculos = VehiculoCodec.DecodeListaVehiculos(reader);
        return StatusCode.Ok;
    }

    public StatusCode Listar(out List<VehiculoDto> vehiculos)
        => Filtrar(new FiltroVehiculo(), out vehiculos);

    private static StatusCode LeerStatus(Message response)
    {
        return (StatusCode)FieldDecoder.DecodeInt(new StringReader(response.Data));
    }
}
