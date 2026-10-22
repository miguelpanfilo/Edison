using Edison.Client.Services;
using Edison.Client.Session;
using Edison.Common.Protocol;

namespace Edison.Client.UI;

public class AuthMenu
{
    private readonly AuthClientService _authService;

    public AuthMenu(AuthClientService authService)
    {
        _authService = authService;
    }

    public async Task ShowRegisterAsync()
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

        StatusCode status = await _authService.RegisterAsync(username, password);

        if (status == StatusCode.Ok)
            Console.WriteLine($"Usuario '{username}' registrado correctamente.");
        else if (status == StatusCode.UserAlreadyExists)
            Console.WriteLine($"Error: el usuario '{username}' ya existe (código {(int)status:D2}).");
        else
            Console.WriteLine($"Error inesperado (código {(int)status:D2}).");
    }

    public async Task ShowLoginAsync()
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

        StatusCode status = await _authService.LoginAsync(username, password);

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

    public async Task ShowLogoutAsync()
    {
        StatusCode status = await _authService.LogoutAsync();

        if (status == StatusCode.Ok)
        {
            CurrentSession.Logout();
            Console.WriteLine("Sesión cerrada.");
        }
        else
            Console.WriteLine($"Error al cerrar sesión (código {(int)status:D2}).");
    }
}
