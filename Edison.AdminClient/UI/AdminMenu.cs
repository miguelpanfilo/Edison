using Edison.Grpc.Statistics;

namespace Edison.AdminClient.UI;

public class AdminMenu
{
    private readonly LiveModelMenu _liveMenu;
    private readonly GeneralMenu _generalMenu;

    public AdminMenu(Statistics.StatisticsClient client)
    {
        _liveMenu = new LiveModelMenu(client);
        _generalMenu = new GeneralMenu(client);
    }

    private static void Pause()
    {
        Console.Write("\nPresione Enter para volver al menú...");
        Console.ReadLine();
    }

    public async Task ShowAsync()
    {
        while (true)
        {
            Console.WriteLine("\n*** EDISON - Administración ***");
            Console.WriteLine("1. Ver estadísticas de un modelo en vivo");
            Console.WriteLine("2. Consulta general");
            Console.WriteLine("0. Salir");
            Console.Write("Opción: ");

            switch (Console.ReadLine()?.Trim())
            {
                case "1":  await _liveMenu.ShowAsync(); break;
                case "2":  await _generalMenu.ShowAsync(); Pause(); break;
                case "0":  return;
                case null: return;
                default:   Console.WriteLine("Opción inválida."); break;
            }
        }
    }
}
