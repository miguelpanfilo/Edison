using Edison.Client.Network;
using Edison.Common.Models;
using Edison.Common.Protocol;

namespace Edison.Client.Services;

/// <summary>
/// Orquesta los comandos de vehículo del lado del cliente. La UI no arma tramas ni conoce
/// la secuencia de comandos; solo entrega datos y recibe códigos de estado.
/// </summary>
public class VehiculoClientService
{
    private readonly ClienteTcp _client;

    public VehiculoClientService(ClienteTcp client)
    {
        _client = client;
    }

    /// <summary>
    /// Da de alta el modelo (comando 10) y, si se indicó una imagen, la sube a continuación (comando 15).
    /// La imagen es opcional: si el alta sale bien pero la imagen falla, el modelo queda creado igual.
    /// </summary>
    public ResultadoAlta Alta(VehiculoDto vehiculo, string? rutaImagen)
    {
        Message response = _client.SendAndReceive(new Message
        {
            Header = "REQ",
            Cmd = CommandCode.AddVehicle,
            Data = VehiculoCodec.EncodeAlta(vehiculo)
        });

        StatusCode statusAlta = LeerStatus(response);
        if (statusAlta != StatusCode.Ok || rutaImagen == null)
            return new ResultadoAlta(statusAlta, null);

        StatusCode statusImagen = SubirImagen(vehiculo.NombreModelo, rutaImagen);
        return new ResultadoAlta(statusAlta, statusImagen);
    }

    public StatusCode SubirImagen(string nombreModelo, string rutaImagen)
    {
        FileInfo archivo = new FileInfo(rutaImagen);

        // Trama con los metadatos y, sin esperar respuesta, el cuerpo binario por bloques.
        // El servidor responde una sola vez, después de consumir todos los bytes.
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

    private static StatusCode LeerStatus(Message response)
    {
        return (StatusCode)FieldDecoder.DecodeInt(new StringReader(response.Data));
    }

    public record ResultadoAlta(StatusCode Vehiculo, StatusCode? Imagen);
}
