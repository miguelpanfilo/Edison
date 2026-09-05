namespace Edison.Client.UI;

public class AuthMenu
{
    public void ShowRegister()
    {
        Console.WriteLine("\n*** Registrarse ***");
        Console.Write("Nombre de usuario: ");
        var username = Console.ReadLine() ?? string.Empty;

        Console.Write("Contraseña: ");
        var password = Console.ReadLine() ?? string.Empty;

        // TODO: send to server via FrameWriter and read response via FrameReader (depends on 0.5/0.6)
        Console.WriteLine("[Pendiente: conexión con servidor]");
    }

    public void ShowLogin()
    {
        Console.WriteLine("\n*** Iniciar sesión ***");
        Console.Write("Nombre de usuario: ");
        var username = Console.ReadLine() ?? string.Empty;

        Console.Write("Contraseña: ");
        var password = Console.ReadLine() ?? string.Empty;

        // TODO: send to server via FrameWriter and read response via FrameReader (depends on 0.5/0.6)
        Console.WriteLine("[Pendiente: conexión con servidor]");
    }
}
