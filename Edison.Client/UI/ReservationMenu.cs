using Edison.Client.Services;
using Edison.Common.Protocol;

namespace Edison.Client.UI;

public class ReservationMenu
{
    private readonly ReservationClientService _reservationService;

    public ReservationMenu(ReservationClientService reservationService)
    {
        _reservationService = reservationService;
    }

    public void ShowRequestReservation()
    {
        Console.WriteLine("\n*** Solicitar reserva ***");

        Console.Write("Nombre del modelo: ");
        string modelName = (Console.ReadLine() ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(modelName))
        {
            Console.WriteLine("El nombre del modelo no puede estar vacío.");
            return;
        }

        var (status, reservationId) = _reservationService.RequestReservation(modelName);

        switch (status)
        {
            case StatusCode.Ok:
                Console.WriteLine($"Reserva creada correctamente. ID: {reservationId}");
                break;
            case StatusCode.NotAuthenticated:
                Console.WriteLine("Error: debe iniciar sesión para solicitar una reserva.");
                break;
            case StatusCode.NotFound:
                Console.WriteLine($"Error: no se encontró el modelo '{modelName}'.");
                break;
            case StatusCode.NoStock:
                Console.WriteLine($"Error: no hay unidades disponibles para '{modelName}'.");
                break;
            case StatusCode.InvalidData:
                Console.WriteLine("Error: el servidor rechazó el nombre del modelo.");
                break;
            default:
                Console.WriteLine($"Error inesperado (código {(int)status:D2}).");
                break;
        }
    }
}
