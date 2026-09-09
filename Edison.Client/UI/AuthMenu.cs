using Edison.Client.Network;
using Edison.Client.Session;
using Edison.Common.Protocol;

namespace Edison.Client.UI;

public class AuthMenu
{
    private readonly ClienteTcp _client;

    public AuthMenu(ClienteTcp client)
    {
        _client = client;
    }

    public void ShowRegister()
    {
        Console.WriteLine("\n*** Registrarse ***");
        Console.Write("Nombre de usuario: ");
        string username = (Console.ReadLine() ?? string.Empty).Trim();

        Console.Write("Contraseña: ");
        string password = (Console.ReadLine() ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            Console.WriteLine("El usuario y la contraseña no pueden estar vacíos.");
            return;
        }

        Message response = _client.SendAndReceive(new Message
        {
            Header = "REQ",
            Cmd = CommandCode.RegisterUser,
            Data = FieldEncoder.EncodeText(username) + FieldEncoder.EncodeText(password)
        });

        StatusCode status = (StatusCode)FieldDecoder.DecodeInt(new StringReader(response.Data));

        if (status == StatusCode.Ok)
            Console.WriteLine($"Usuario '{username}' registrado correctamente.");
        else if (status == StatusCode.UserAlreadyExists)
            Console.WriteLine($"Error: el usuario '{username}' ya existe (código {(int)status:D2}).");
        else
            Console.WriteLine($"Error inesperado (código {(int)status:D2}).");
    }

    public void ShowLogin()
    {
        Console.WriteLine("\n*** Iniciar sesión ***");
        Console.Write("Nombre de usuario: ");
        string username = (Console.ReadLine() ?? string.Empty).Trim();

        Console.Write("Contraseña: ");
        string password = (Console.ReadLine() ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            Console.WriteLine("El usuario y la contraseña no pueden estar vacíos.");
            return;
        }

        Message response = _client.SendAndReceive(new Message
        {
            Header= "REQ",
            Cmd= CommandCode.Login,
            Data= FieldEncoder.EncodeText(username) + FieldEncoder.EncodeText(password)
        });

        StatusCode status = (StatusCode)FieldDecoder.DecodeInt(new StringReader(response.Data));

        if (status == StatusCode.Ok)
        {
            CurrentSession.Login(username);
            Console.WriteLine($"Sesión iniciada como {username}.");
        }
        else if (status == StatusCode.InvalidCredentials)
            Console.WriteLine("Credenciales inválidas.");
        else
            Console.WriteLine($"Error inesperado (código {(int)status:D2}).");
    }

    public void ShowLogout()
    {
        Message response = _client.SendAndReceive(new Message
        {
            Header= "REQ",
            Cmd= CommandCode.Logout,
            Data= string.Empty
        });

        StatusCode status = (StatusCode)FieldDecoder.DecodeInt(new StringReader(response.Data));

        if (status == StatusCode.Ok)
        {
            CurrentSession.Logout();
            Console.WriteLine("Sesión cerrada.");
        }
        else
            Console.WriteLine($"Error al cerrar sesión (código {(int)status:D2}).");
    }
}
