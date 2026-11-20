using Edison.PaymentsClient.Api;

namespace Edison.PaymentsClient.UI;

public class ReservationsMenu
{
    private readonly EdisonApi _api;

    public ReservationsMenu(EdisonApi api)
    {
        _api = api;
    }

    public async Task ShowAsync()
    {
        while (true)
        {
            List<MyReservation> reservations;
            try
            {
                reservations = await _api.GetMyReservationsAsync();
            }
            catch (ApiException ex)
            {
                Console.WriteLine(ex.Message);
                return;
            }

            MyReservation? reservation = Choose(reservations);
            if (reservation == null)
                return;
            if (!await ShowReservationAsync(reservation))
                return;
        }
    }

    private static MyReservation? Choose(List<MyReservation> reservations)
    {
        Console.WriteLine("\n--- Mis reservas ---");
        if (reservations.Count == 0)
        {
            Console.WriteLine("No tiene reservas.");
            MainMenu.Pause();
            return null;
        }

        for (int i = 0; i < reservations.Count; i++)
        {
            MyReservation r = reservations[i];
            Console.WriteLine($"{i + 1}. {r.VehicleModelName} | {Format.ReservationState(r.State)} | " +
                              $"{Format.Money(r.ReservedPrice)} | {r.PaymentCondition}");
        }
        Console.WriteLine("0. Volver");

        while (true)
        {
            Console.Write("Reserva: ");
            string? input = Console.ReadLine()?.Trim();
            if (input == null || input == "0")
                return null;
            if (int.TryParse(input, out int option) && option >= 1 && option <= reservations.Count)
                return reservations[option - 1];
            Console.WriteLine("Opción inválida.");
        }
    }

    // Devuelve false si hay que volver al menú principal (por ejemplo, porque venció la sesión).
    private async Task<bool> ShowReservationAsync(MyReservation reservation)
    {
        Console.WriteLine($"\n--- {reservation.VehicleModelName} ({Format.ReservationState(reservation.State)}, " +
                          $"{Format.Money(reservation.ReservedPrice)}) ---");
        Console.WriteLine("1. Pedir pago");
        Console.WriteLine("2. Ver pagos de la reserva");
        Console.WriteLine("0. Volver");
        Console.Write("Opción: ");

        try
        {
            switch (Console.ReadLine()?.Trim())
            {
                case "1": await PayAsync(reservation); MainMenu.Pause(); break;
                case "2": await ShowPaymentsAsync(reservation); MainMenu.Pause(); break;
                case null: return false;
            }
        }
        catch (ApiException ex)
        {
            Console.WriteLine(ex.Message);
            if (ex.Failure == ApiFailure.SessionExpired)
                return false;
            MainMenu.Pause();
        }
        return true;
    }

    private async Task PayAsync(MyReservation reservation)
    {
        // Una clave por operación de pago. Si no se sabe si el pedido llegó, se repite con la misma clave
        // y el servidor de pagos devuelve el intento ya creado en lugar de crear otro.
        string requestKey = Guid.NewGuid().ToString();
        PaymentAttempt? attempt = await WithRetryAsync(() => _api.RequestPaymentAsync(reservation.Id, requestKey));
        if (attempt == null)
            return;
        Console.WriteLine($"Solicitud de pago {attempt.AttemptId}: {Format.Payment(attempt)}");

        if (attempt.State != "Pending")
            return;

        Console.WriteLine("\nResultado del pago simulado:");
        Console.WriteLine("1. Acreditar");
        Console.WriteLine("2. Rechazar");
        Console.WriteLine("0. Dejar pendiente");
        Console.Write("Opción: ");
        string? outcome = Console.ReadLine()?.Trim() switch
        {
            "1" => "accredited",
            "2" => "rejected",
            _ => null
        };
        if (outcome == null)
        {
            Console.WriteLine("El pago quedó pendiente.");
            return;
        }

        attempt = await WithRetryAsync(() => _api.ProcessPaymentAsync(attempt.AttemptId, outcome));
        if (attempt != null)
            Console.WriteLine($"Pago {attempt.AttemptId}: {Format.Payment(attempt)}");
    }

    private static async Task<PaymentAttempt?> WithRetryAsync(Func<Task<PaymentAttempt>> send)
    {
        while (true)
        {
            try
            {
                return await send();
            }
            catch (ApiException ex) when (ex.Failure == ApiFailure.Unreachable)
            {
                Console.WriteLine($"{ex.Message} No se sabe si el pedido llegó.");
                Console.Write("¿Reintentar con los mismos datos? (s/n): ");
                if (!string.Equals(Console.ReadLine()?.Trim(), "s", StringComparison.OrdinalIgnoreCase))
                    return null;
            }
        }
    }

    private async Task ShowPaymentsAsync(MyReservation reservation)
    {
        List<PaymentAttempt> attempts = await _api.GetReservationPaymentsAsync(reservation.Id);
        Console.WriteLine($"\n--- Pagos de {reservation.VehicleModelName} ---");
        if (attempts.Count == 0)
        {
            Console.WriteLine("La reserva no tiene pagos.");
            return;
        }
        foreach (PaymentAttempt attempt in attempts)
            Console.WriteLine($"{attempt.CreatedAt.Replace('T', ' ')} | {Format.Payment(attempt)}");
    }
}
