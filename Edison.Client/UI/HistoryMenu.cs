using Edison.Client.Services;
using Edison.Common.Models;
using Edison.Common.Protocol;

namespace Edison.Client.UI;

public class HistoryMenu
{
    private readonly HistoryClientService _historyService;

    public HistoryMenu(HistoryClientService historyService)
    {
        _historyService = historyService;
    }

    public void ShowHistory()
    {
        Console.WriteLine("\n*** Historial de actividades ***");

        var (status, activities) = _historyService.GetHistory();

        if (status != StatusCode.Ok)
        {
            Console.WriteLine($"Error al obtener el historial (código {(int)status:D2}).");
            return;
        }

        if (activities!.Count == 0)
        {
            Console.WriteLine("No hay actividades registradas.");
            return;
        }

        Console.WriteLine($"{"Fecha/Hora",-22} {"Tipo",-20} {"Detalle"}");
        Console.WriteLine(new string('-', 60));

        foreach (ActivityDto activity in activities)
        {
            string timestamp = activity.Timestamp.ToString("dd/MM/yyyy HH:mm:ss");
            string detail = string.IsNullOrEmpty(activity.Detail) ? "-" : activity.Detail;
            Console.WriteLine($"{timestamp,-22} {activity.ActivityType,-20} {detail}");
        }
    }
}
