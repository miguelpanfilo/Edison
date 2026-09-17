using System.Net.Sockets;
using Edison.Common.Models;
using Edison.Common.Network;
using Edison.Common.Protocol;
using Edison.Server.Services.Interfaces;
using Edison.Server.Storage.Interfaces;

namespace Edison.Server.Network;

public class ClientHandler
{
    private readonly Socket _socket;
    private readonly int _clientId;
    private readonly IAuthService _authService;
    private readonly IVehiculoService _vehiculoService;
    private readonly IImagenStorage _imagenStorage;
    private NetworkHelper? _network;
    private string? _authenticatedUsername;

    public ClientHandler(Socket socket, int clientId, IAuthService authService,
                         IVehiculoService vehiculoService, IImagenStorage imagenStorage)
    {
        _socket = socket;
        _clientId = clientId;
        _authService = authService;
        _vehiculoService = vehiculoService;
        _imagenStorage = imagenStorage;
    }

    public void Handle()
    {
        Console.WriteLine($"Cliente #{_clientId} conectado.");
        _network = new NetworkHelper(_socket);
        FrameReader reader = new FrameReader(_network);
        FrameWriter writer = new FrameWriter(_network);
        bool connected = true;

        while (connected)
        {
            try
            {
                Message request = reader.Read();
                Console.WriteLine($"Cliente #{_clientId} {DescribeCommand(request.Cmd)}.");

                Message response = request.Cmd switch
                {
                    CommandCode.RegisterUser => HandleRegister(request),
                    CommandCode.Login => HandleLogin(request),
                    CommandCode.Logout => HandleLogout(request),
                    CommandCode.AddVehicle => HandleAddVehicle(request),
                    CommandCode.UpdateVehicle => HandleUpdateVehicle(request),
                    CommandCode.ListVehicles => HandleListVehicles(request),
                    CommandCode.UploadImage => HandleUploadImage(request),
                    _ => BuildResponse(request.Cmd, StatusCode.InvalidData)
                };

                writer.Write(response);
            }
            catch (SocketException)
            {
                connected = false;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Cliente #{_clientId} error inesperado: {ex.GetType().Name} — {ex.Message}");
                connected = false;
            }
        }

        Console.WriteLine($"Cliente #{_clientId} desconectado.");
        _network.Disconnect();
    }

    private Message HandleLogin(Message request)
    {
        StringReader sr = new StringReader(request.Data);
        string username = FieldDecoder.DecodeText(sr);
        string password = FieldDecoder.DecodeText(sr);

        StatusCode status = _authService.Login(username, password);
        if (status == StatusCode.Ok)
            _authenticatedUsername = username;

        Console.WriteLine($"Login de '{username}'. Estado: {DescribeStatus(status)}");
        return BuildResponse(CommandCode.Login, status);
    }

    private Message HandleLogout(Message request)
    {
        string username = _authenticatedUsername ?? "desconocido";
        StatusCode status = _authService.Logout(username);
        _authenticatedUsername = null;

        Console.WriteLine($"Logout de '{username}'. Estado: {DescribeStatus(status)}");
        return BuildResponse(CommandCode.Logout, status);
    }

    private Message HandleRegister(Message request)
    {
        StringReader sr = new StringReader(request.Data);
        string username = FieldDecoder.DecodeText(sr);
        string password = FieldDecoder.DecodeText(sr);

        StatusCode status = _authService.Register(username, password);
        Console.WriteLine($"Registro de '{username}'. Estado: {DescribeStatus(status)}");

        return BuildResponse(CommandCode.RegisterUser, status);
    }

    private Message HandleAddVehicle(Message request)
    {
        if (!EstaAutenticado())
            return BuildResponse(CommandCode.AddVehicle, StatusCode.NotAuthenticated);

        VehiculoDto vehiculo;
        try
        {
            vehiculo = VehiculoCodec.DecodeAlta(new StringReader(request.Data));
        }
        catch (FormatException)
        {
            return BuildResponse(CommandCode.AddVehicle, StatusCode.InvalidData);
        }

        StatusCode status = _vehiculoService.Alta(vehiculo, _authenticatedUsername!);
        Console.WriteLine($"Alta de modelo '{vehiculo.NombreModelo}' por '{_authenticatedUsername}'. Estado: {DescribeStatus(status)}");

        return BuildResponse(CommandCode.AddVehicle, status);
    }

    private Message HandleListVehicles(Message request)
    {
        if (!EstaAutenticado())
            return BuildResponse(CommandCode.ListVehicles, StatusCode.NotAuthenticated);

        FiltroVehiculo filtro;
        try
        {
            filtro = VehiculoCodec.DecodeFiltro(new StringReader(request.Data));
        }
        catch (FormatException)
        {
            return BuildResponse(CommandCode.ListVehicles, StatusCode.InvalidData);
        }

        IReadOnlyList<VehiculoDto> lista = _vehiculoService.Filtrar(filtro);
        Console.WriteLine($"Cliente #{_clientId} listó vehículos ({lista.Count} resultado/s).");

        return new Message
        {
            Header = "RES",
            Cmd = CommandCode.ListVehicles,
            Data = FieldEncoder.EncodeInt((int)StatusCode.Ok, 2) + VehiculoCodec.EncodeListaVehiculos(lista)
        };
    }

    private Message HandleUpdateVehicle(Message request)
    {
        if (!EstaAutenticado())
            return BuildResponse(CommandCode.UpdateVehicle, StatusCode.NotAuthenticated);

        VehiculoCodec.ModificacionVehiculo mod;
        try
        {
            mod = VehiculoCodec.DecodeModificar(new StringReader(request.Data));
        }
        catch (FormatException)
        {
            return BuildResponse(CommandCode.UpdateVehicle, StatusCode.InvalidData);
        }

        VehiculoDto datosNuevos = new VehiculoDto
        {
            Descripcion = mod.Descripcion,
            Precio = mod.Precio,
            FechaEntregaPrometida = mod.FechaEntregaPrometida,
            Stock = mod.Stock
        };

        StatusCode status = _vehiculoService.Modificar(mod.NombreModelo, datosNuevos, _authenticatedUsername!);
        Console.WriteLine($"Modificación de '{mod.NombreModelo}' por '{_authenticatedUsername}'. Estado: {DescribeStatus(status)}");

        return BuildResponse(CommandCode.UpdateVehicle, status);
    }

    private Message HandleUploadImage(Message request)
    {
        // El cliente ya mandó los bytes de la imagen detrás de la trama: aunque se rechace,
        // hay que consumirlos para que el stream quede alineado con la próxima trama.
        VehiculoCodec.SubidaImagen subida;
        try
        {
            subida = VehiculoCodec.DecodeSubidaImagen(new StringReader(request.Data));
        }
        catch (FormatException)
        {
            throw new InvalidDataException("Trama de subida de imagen malformada: no se puede saber cuántos bytes siguen, se cierra la conexión.");
        }

        StatusCode status = EstaAutenticado()
            ? _vehiculoService.PuedeSubirImagen(subida.NombreModelo, _authenticatedUsername!)
            : StatusCode.NotAuthenticated;

        if (status != StatusCode.Ok)
        {
            FileTransfer.Discard(_network!, subida.TamanoEnBytes);
            Console.WriteLine($"Imagen para '{subida.NombreModelo}' rechazada. Estado: {DescribeStatus(status)}");
            return BuildResponse(CommandCode.UploadImage, status);
        }

        string ruta = _imagenStorage.RutaPara(subida.NombreModelo, subida.Extension);
        FileStream archivo;
        try
        {
            archivo = new FileStream(ruta, FileMode.Create, FileAccess.Write);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.WriteLine($"No se pudo crear '{ruta}': {ex.Message}");
            FileTransfer.Discard(_network!, subida.TamanoEnBytes);
            return BuildResponse(CommandCode.UploadImage, StatusCode.InternalError);
        }

        try
        {
            using (archivo)
            {
                FileTransfer.Receive(_network!, archivo, subida.TamanoEnBytes);
            }
        }
        catch (SocketException)
        {
            Console.WriteLine($"Imagen '{ruta}' incompleta, se elimina.");
            _imagenStorage.Eliminar(ruta);
            throw;
        }

        status = _vehiculoService.AsociarImagen(subida.NombreModelo, ruta);
        Console.WriteLine($"Imagen de '{subida.NombreModelo}' guardada en '{ruta}' ({subida.TamanoEnBytes} bytes). Estado: {DescribeStatus(status)}");

        return BuildResponse(CommandCode.UploadImage, status);
    }

    private bool EstaAutenticado()
    {
        return _authenticatedUsername != null;
    }

    private static string DescribeStatus(StatusCode status)
    {
        switch (status)
        {
            case StatusCode.Ok:return "Ok";
            case StatusCode.UserAlreadyExists:return "Usuario ya existe";
            case StatusCode.InvalidCredentials:return "Credenciales inválidas";
            case StatusCode.NotAuthenticated:return "No autenticado";
            case StatusCode.NotFound:return "No encontrado";
            case StatusCode.NoStock:return "Sin stock";
            case StatusCode.OperationNotAllowed: return "Operación no permitida";
            case StatusCode.InvalidData:return "Datos inválidos";
            case StatusCode.VehicleAlreadyExists:return "Modelo ya existe";
            case StatusCode.InternalError:return "Error interno";
            default: return status.ToString();
        }
    }

    private static string DescribeCommand(CommandCode cmd)
    {
        switch (cmd)
        {
            case CommandCode.RegisterUser: return "solicita registrar usuario";
            case CommandCode.Login: return "solicita iniciar sesión";
            case CommandCode.Logout: return "solicita cerrar sesión";
            case CommandCode.AddVehicle: return "solicita dar de alta un modelo";
            case CommandCode.UpdateVehicle: return "solicita modificar un modelo";
            case CommandCode.ListVehicles: return "solicita listar/filtrar vehículos";
            case CommandCode.UploadImage: return "envía la imagen de un modelo";
            default:return cmd.ToString();
        }
    }
    private static Message BuildResponse(CommandCode cmd, StatusCode status)
    {
        return new Message
        {
            Header = "RES",
            Cmd = cmd,
            Data = FieldEncoder.EncodeInt((int)status, 2)
        };
    }
}
