using Edison.Client.Models;
using Edison.Client.Services;
using Edison.Common.Models;
using Edison.Common.Protocol;

namespace Edison.Client.UI;

public class ReservationMenu
{
    private readonly ReservationClientService _reservationService;

    public ReservationMenu(ReservationClientService reservationService)
    {
        _reservationService = reservationService;
    }

    public async Task ShowRequestReservationAsync()
    {
        Console.WriteLine("\n*** Solicitar reserva ***");

        Console.Write("Nombre del modelo: ");
        string modelName = (Console.ReadLine() ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(modelName))
        {
            Console.WriteLine("El nombre del modelo no puede estar vacío.");
            return;
        }

        ReservationResult result = await _reservationService.RequestReservationAsync(modelName);

        switch (result.Status)
        {
            case StatusCode.Ok:
                Console.WriteLine($"Reserva creada correctamente. ID: {result.ReservationId}");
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
                Console.WriteLine($"Error inesperado (código {(int)result.Status:D2}).");
                break;
        }
    }

    public async Task ShowCancelReservationAsync()
    {
        Console.WriteLine("\n*** Cancelar reserva ***");
        Console.Write("ID de la reserva: ");
        string input = (Console.ReadLine() ?? string.Empty).Trim();

        if (!Guid.TryParse(input, out Guid reservationId) || reservationId == Guid.Empty)
        {
            Console.WriteLine("El ID de la reserva no es válido.");
            return;
        }

        StatusCode status = await _reservationService.CancelReservationAsync(reservationId);
        switch (status)
        {
            case StatusCode.Ok:
                Console.WriteLine("Reserva cancelada. La unidad volvió a estar disponible.");
                break;
            case StatusCode.NotAuthenticated:
                Console.WriteLine("Debe iniciar sesión para cancelar una reserva.");
                break;
            case StatusCode.NotFound:
                Console.WriteLine("No se encontró una reserva propia con ese ID.");
                break;
            case StatusCode.OperationNotAllowed:
                Console.WriteLine("La reserva no se puede cancelar: ya está cancelada, rechazada, vendida o tiene un pago en curso.");
                break;
            case StatusCode.InvalidData:
                Console.WriteLine("El servidor rechazó el ID de la reserva.");
                break;
            default:
                Console.WriteLine($"Error al cancelar la reserva (código {(int)status:D2}).");
                break;
        }
    }

    public async Task ShowReservationsAsync()
    {
        Console.WriteLine("\n*** Mis reservas ***");
        var (status, reservations) = await _reservationService.GetReservationsAsync();

        if (status != StatusCode.Ok)
        {
            Console.WriteLine($"Error al consultar reservas (código {(int)status:D2}).");
            return;
        }

        if (reservations!.Count == 0)
        {
            Console.WriteLine("No tiene reservas registradas.");
            return;
        }

        foreach (ReservationDto reservation in reservations)
        {
            Console.WriteLine($"\nID: {reservation.Id}");
            Console.WriteLine($"Modelo: {reservation.VehicleModelName}");
            Console.WriteLine($"Creación: {reservation.CreationDate:dd/MM/yyyy HH:mm:ss}");
            Console.WriteLine($"Estado: {DescribeState(reservation.State)}");
            Console.WriteLine($"Última actualización: {reservation.LastUpdateDate:dd/MM/yyyy HH:mm:ss}");
        }
    }

    private static string DescribeState(ReservationState state)
    {
        return state switch
        {
            ReservationState.Pending => "Pendiente",
            ReservationState.Confirmed => "Confirmada",
            ReservationState.Rejected => "Rechazada",
            ReservationState.Cancelled => "Cancelada",
            ReservationState.Sold => "Vendida",
            _ => state.ToString()
        };
    }
}
