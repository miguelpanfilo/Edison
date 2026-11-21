using Edison.PaymentsClient.Api;

namespace Edison.PaymentsClient.UI;

public class MainMenu
{
    private readonly EdisonApi _api;
    private readonly Session _session;
    private readonly LiveCatalogView _liveCatalog;
    private readonly PaymentsMenu _payments;

    public MainMenu(EdisonApi api, Session session)
    {
        _api = api;
        _session = session;
        _liveCatalog = new LiveCatalogView(session);
        _payments = new PaymentsMenu(api);
    }

    public static void Pause()
    {
        Console.Write("\nPresione Enter para volver al menú...");
        Console.ReadLine();
    }

    public async Task ShowAsync()
    {
        while (true)
        {
            bool keepRunning = _session.IsActive ? await ShowUserMenuAsync() : await ShowLoginMenuAsync();
            if (!keepRunning)
                return;
        }
    }

    private async Task<bool> ShowLoginMenuAsync()
    {
        Console.WriteLine("\n*** EDISON - Pagos ***");
        Console.WriteLine("1. Iniciar sesión");
        Console.WriteLine("0. Salir");
        Console.Write("Opción: ");

        switch (Console.ReadLine()?.Trim())
        {
            case "1": await LoginAsync(); break;
            case "0": return false;
            case null: return false;
            default: Console.WriteLine("Opción inválida."); break;
        }
        return true;
    }

    private async Task<bool> ShowUserMenuAsync()
    {
        Console.WriteLine($"\n*** EDISON - Pagos ({_session.Username}) ***");
        Console.WriteLine("1. Catálogo en vivo");
        Console.WriteLine("2. Pagar una reserva");
        Console.WriteLine("3. Mis pagos");
        Console.WriteLine("9. Cerrar sesión");
        Console.WriteLine("0. Salir");
        Console.Write("Opción: ");

        switch (Console.ReadLine()?.Trim())
        {
            case "1": await _liveCatalog.ShowAsync(); break;
            case "2": await RunAsync(_payments.PayAsync); break;
            case "3": await RunAsync(_payments.ShowMyPaymentsAsync); break;
            case "9": Logout(); break;
            case "0": return false;
            case null: return false;
            default: Console.WriteLine("Opción inválida."); break;
        }
        return true;
    }

    private async Task LoginAsync()
    {
        Console.Write("Usuario: ");
        string username = (Console.ReadLine() ?? string.Empty).Trim();
        Console.Write("Contraseña: ");
        string password = (Console.ReadLine() ?? string.Empty).Trim();

        if (username.Length == 0 || password.Length == 0)
        {
            Console.WriteLine("El usuario y la contraseña no pueden estar vacíos.");
            return;
        }

        try
        {
            await _api.LoginAsync(username, password);
            Console.WriteLine($"Sesión iniciada como {username}.");
        }
        catch (ApiException ex)
        {
            Console.WriteLine(ex.Message);
        }
    }

    private void Logout()
    {
        _session.End();
        Console.WriteLine("Sesión cerrada. El token se descartó de este cliente.");
    }

    private static async Task RunAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (ApiException ex)
        {
            Console.WriteLine(ex.Message);
            if (ex.Failure == ApiFailure.SessionExpired)
                return;
        }
        Pause();
    }
}
