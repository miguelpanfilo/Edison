using System.Net.Sockets;
using Edison.Common.Network;
using Edison.Common.Protocol;
using Edison.Server.Services.Interfaces;

namespace Edison.Server.Network;

public class ClientHandler
{
    private readonly Socket _socket;
    private readonly int _clientId;
    private readonly IAuthService _authService;

    public ClientHandler(Socket socket, int clientId, IAuthService authService)
    {
        _socket = socket;
        _clientId = clientId;
        _authService = authService;
    }

    public void Handle()
    {
        Console.WriteLine($"Cliente #{_clientId} conectado.");
        NetworkHelper network = new NetworkHelper(_socket);
        FrameReader reader = new FrameReader(network);
        FrameWriter writer = new FrameWriter(network);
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
                    _ => BuildResponse(request.Cmd, StatusCode.InvalidData)
                };

                writer.Write(response);
            }
            catch (SocketException)
            {
                connected = false;
            }
        }

        Console.WriteLine($"Cliente #{_clientId} desconectado.");
        network.Disconnect();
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
