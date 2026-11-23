using Edison.PaymentsClient.Api;

namespace Edison.PaymentsClient.UI;

public class PaymentsMenu
{
    private readonly EdisonApi _api;

    public PaymentsMenu(EdisonApi api)
    {
        _api = api;
    }

    public async Task PayAsync()
    {
        List<MyReservation> reservations = await _api.GetMyReservationsAsync();
        List<(MyReservation Reservation, PaymentAttempt? Pending)> payable = new();
        foreach (MyReservation reservation in reservations.Where(r => r.State == "Confirmed"))
        {
            List<PaymentAttempt> attempts = await _api.GetReservationPaymentsAsync(reservation.Id);
            if (attempts.Any(a => a.State is "Accredited" or "Sold"))
                continue;
            payable.Add((reservation, attempts.FirstOrDefault(a => a.State == "Pending")));
        }

        Console.WriteLine("\n--- Pagar una reserva ---");
        int unconfirmed = reservations.Count(r => r.State == "Pending");
        if (unconfirmed > 0)
            Console.WriteLine($"Reservas todavía sin confirmar: {unconfirmed}. Se pueden pagar cuando se confirmen.");
        if (payable.Count == 0)
        {
            Console.WriteLine("No tiene reservas confirmadas pendientes de pago.");
            return;
        }

        for (int i = 0; i < payable.Count; i++)
        {
            (MyReservation r, PaymentAttempt? pending) = payable[i];
            string note = pending != null ? $" | tiene un pago {Format.Processing(pending.Processing)}" : string.Empty;
            Console.WriteLine($"{i + 1}. {r.VehicleModelName} | {Format.Money(r.ReservedPrice)}{note}");
        }
        Console.WriteLine("0. Volver");

        int? option = ReadOption(payable.Count);
        if (option == null)
            return;
        (MyReservation chosen, PaymentAttempt? attempt) = payable[option.Value - 1];

        if (attempt == null)
        {
            // Una clave por operación de pago. Si no se sabe si el pedido llegó, se repite con la misma clave
            // y el servidor de pagos devuelve el intento ya creado en lugar de crear otro.
            string requestKey = Guid.NewGuid().ToString();
            attempt = await WithRetryAsync(() => _api.RequestPaymentAsync(chosen.Id, requestKey));
            if (attempt == null)
                return;
        }

        string? outcome;
        if (attempt.Processing == "InProgress")
        {
            Console.WriteLine("\nEl pago ya está en proceso con el resultado que se eligió antes.");
            if (!Confirm("¿Continuarlo?"))
                return;
            // El servidor completa el pago con el resultado ya registrado e ignora el que se envía.
            outcome = "accredited";
        }
        else
        {
            outcome = ReadOutcome();
            if (outcome == null)
            {
                Console.WriteLine("El pago quedó sin procesar. Se puede procesar después desde esta misma opción.");
                return;
            }
        }

        attempt = await WithRetryAsync(() => _api.ProcessPaymentAsync(attempt.AttemptId, outcome));
        if (attempt != null)
            Console.WriteLine($"\n{chosen.VehicleModelName}: {Format.Payment(attempt)}");
    }

    public async Task ShowMyPaymentsAsync()
    {
        List<MyReservation> reservations = await _api.GetMyReservationsAsync();
        List<(string Model, PaymentAttempt Attempt)> payments = new();
        foreach (MyReservation reservation in reservations)
        {
            foreach (PaymentAttempt attempt in await _api.GetReservationPaymentsAsync(reservation.Id))
                payments.Add((reservation.VehicleModelName, attempt));
        }

        Console.WriteLine("\n--- Mis pagos ---");
        if (payments.Count == 0)
        {
            Console.WriteLine("No tiene pagos.");
            return;
        }

        Console.WriteLine($"{"Fecha",-12} {"Modelo",-22} {"Estado",-22} {"Monto",10}  Detalle");
        foreach ((string model, PaymentAttempt attempt) in payments.OrderByDescending(p => p.Attempt.CreatedAt))
        {
            Console.WriteLine($"{Format.Date(attempt.CreatedAt),-12} {model,-22} {Format.PaymentState(attempt.State),-22} " +
                              $"{Format.Money(attempt.AuthorizedAmount),10}  {Format.PaymentDetail(attempt)}");
        }
    }

    private static int? ReadOption(int count)
    {
        while (true)
        {
            Console.Write("Reserva: ");
            string? input = Console.ReadLine()?.Trim();
            if (input == null || input == "0")
                return null;
            if (int.TryParse(input, out int option) && option >= 1 && option <= count)
                return option;
            Console.WriteLine("Opción inválida.");
        }
    }

    private static string? ReadOutcome()
    {
        Console.WriteLine("\nResultado del pago simulado:");
        Console.WriteLine("1. Acreditar");
        Console.WriteLine("2. Rechazar");
        Console.WriteLine("0. Dejar sin procesar");
        while (true)
        {
            Console.Write("Opción: ");
            switch (Console.ReadLine()?.Trim())
            {
                case "1":
                    return "accredited";
                case "2":
                    return "rejected";
                case "0" or null:
                    return null;
                default:
                    Console.WriteLine("Opción inválida.");
                    break;
            }
        }
    }

    private static bool Confirm(string question)
    {
        Console.Write($"{question} (s/n): ");
        return string.Equals(Console.ReadLine()?.Trim(), "s", StringComparison.OrdinalIgnoreCase);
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
                if (!Confirm("¿Reintentar con los mismos datos?"))
                    return null;
            }
        }
    }
}
