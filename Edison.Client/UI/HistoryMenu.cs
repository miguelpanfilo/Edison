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

    public async Task ShowHistoryAsync()
    {
        Console.WriteLine("\n*** Historial de actividades ***");

        var (status, activities) = await _historyService.GetHistoryAsync();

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

        Console.WriteLine($"{"Fecha/Hora",-22} {"Tipo",-25} {"Detalle"}");
        Console.WriteLine(new string('-', 65));

        foreach (ActivityDto activity in activities)
        {
            string timestamp = activity.Timestamp.ToString("dd/MM/yyyy HH:mm:ss");
            string detail = string.IsNullOrEmpty(activity.Detail) ? "-" : activity.Detail;
            Console.WriteLine($"{timestamp,-22} {DescribeActivityType(activity.ActivityType),-25} {detail}");
        }
    }

    private static string DescribeActivityType(string activityType)
    {
        return activityType switch
        {
            "Register"           => "Registro",
            "Login"              => "Inicio de sesión",
            "Logout"             => "Cierre de sesión",
            "AddVehicle"         => "Alta de modelo",
            "UpdateVehicle"      => "Modificación de modelo",
            "DeleteVehicle"      => "Baja de modelo",
            "RequestReservation" => "Solicitud de reserva",
            "CancelReservation"  => "Cancelación de reserva",
            "Purchase"           => "Compra",
            _                    => activityType
        };
    }
}
