using System.Globalization;
using Edison.Grpc.Statistics;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;

namespace Edison.AdminClient.UI;

public class GeneralMenu
{
    private static readonly TimeSpan CallTimeout = TimeSpan.FromSeconds(5);
    private static readonly CultureInfo Uruguay = CultureInfo.GetCultureInfo("es-UY");

    private readonly Statistics.StatisticsClient _client;

    public GeneralMenu(Statistics.StatisticsClient client)
    {
        _client = client;
    }

    public async Task ShowAsync()
    {
        Console.WriteLine("\n--- Consulta general ---");
        Console.WriteLine("Deje un campo vacío para no filtrar por él. Fechas: dd/MM/yyyy o dd/MM/yyyy HH:mm.");

        var request = new GeneralRequest();
        Console.Write("Modelo: ");
        string? model = Console.ReadLine()?.Trim();
        if (!string.IsNullOrEmpty(model))
            request.ModelName = model;

        DateTime? from = ReadDate("Desde: ", endOfDay: false);
        if (from != null)
            request.From = ToTimestamp(from.Value);

        DateTime? to = ReadDate("Hasta: ", endOfDay: true);
        if (to != null)
            request.To = ToTimestamp(to.Value);

        try
        {
            GeneralResponse response = await _client.GetGeneralAsync(
                request,
                deadline: DateTime.UtcNow.Add(CallTimeout));
            Print(response);
        }
        catch (RpcException ex)
        {
            Console.WriteLine(RpcErrorMessage.For(ex));
        }
    }

    private static DateTime? ReadDate(string prompt, bool endOfDay)
    {
        while (true)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine()?.Trim();
            if (string.IsNullOrEmpty(input))
                return null;
            if (DateTime.TryParseExact(input, "dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dateTime))
                return dateTime;
            if (DateTime.TryParseExact(input, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date))
                return endOfDay ? date.AddDays(1).AddTicks(-1) : date;
            Console.WriteLine("Fecha inválida. Use dd/MM/yyyy o dd/MM/yyyy HH:mm.");
        }
    }

    private static Timestamp ToTimestamp(DateTime local) =>
        Timestamp.FromDateTime(DateTime.SpecifyKind(local, DateTimeKind.Local).ToUniversalTime());

    private static void Print(GeneralResponse response)
    {
        Console.WriteLine("\n--- Totales ---");
        Console.WriteLine($"Reservas confirmadas (actuales): {response.ConfirmedReservations}");
        Console.WriteLine($"Ventas: {response.TotalSales}");
        Console.WriteLine($"Facturación: {Money(response.TotalRevenue)}");

        Console.WriteLine("\n--- Ranking ---");
        if (response.Ranking.Count == 0)
            Console.WriteLine("No hay modelos.");
        else
        {
            Console.WriteLine($"{"#",3}  {"Modelo",-20} {"Estado",-10} {"Ventas",6} {"Facturación",14} {"Confirmadas",11}");
            int position = 1;
            foreach (ModelStatistics model in response.Ranking)
                Console.WriteLine($"{position++,3}  {model.ModelName,-20} {Status(model),-10} {model.Sales,6} {Money(model.Revenue),14} {model.ConfirmedReservations,11}");
        }

        Console.WriteLine($"\n--- Ventas ({response.Sales.Count}) ---");
        if (response.Sales.Count == 0)
            Console.WriteLine("No hay ventas para el filtro indicado.");
        foreach (Sale sale in response.Sales)
            Console.WriteLine($"{sale.SoldAt.ToDateTime().ToLocalTime():dd/MM/yyyy HH:mm}  {sale.ModelName,-20} {sale.BuyerUsername,-15} {Money(sale.Amount),12}");
    }

    private static string Status(ModelStatistics model) =>
        !model.HasIsActive ? "Sin datos" : model.IsActive ? "Activo" : "Inactivo";

    private static string Money(long amount) => $"$ {amount.ToString("N0", Uruguay)}";
}
