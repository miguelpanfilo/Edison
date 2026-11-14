using Edison.Grpc.Statistics;

namespace Edison.AdminClient.UI;

public class AdminMenu
{
    private readonly Statistics.StatisticsClient _client;

    public AdminMenu(Statistics.StatisticsClient client)
    {
        _client = client;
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

            switch (Console.ReadLine())
            {
                case "1":  await ShowLiveModelAsync(); break;
                case "2":  await ShowGeneralAsync(); Pause(); break;
                case "0":  return;
                case null: return;
                default:   Console.WriteLine("Opción inválida."); break;
            }
        }
    }

    private Task ShowLiveModelAsync()
    {
        Console.WriteLine("Todavía no implementado.");
        return Task.CompletedTask;
    }

    private Task ShowGeneralAsync()
    {
        Console.WriteLine("Todavía no implementado.");
        return Task.CompletedTask;
    }
}
