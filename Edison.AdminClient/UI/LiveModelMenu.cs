using Edison.Grpc.Statistics;
using Grpc.Core;

namespace Edison.AdminClient.UI;

public class LiveModelMenu
{
    private static readonly TimeSpan CallTimeout = TimeSpan.FromSeconds(5);

    private readonly Statistics.StatisticsClient _client;

    public LiveModelMenu(Statistics.StatisticsClient client)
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
            List<ModelStatistics>? catalog = await LoadCatalogAsync();
            if (catalog == null)
            {
                Pause();
                return;
            }

            string? modelName = ChooseModel(catalog);
            if (modelName == null)
                return;

            bool changeModel = await WatchAsync(modelName);
            if (!changeModel)
                return;
        }
    }

    private async Task<List<ModelStatistics>?> LoadCatalogAsync()
    {
        try
        {
            GeneralResponse response = await _client.GetGeneralAsync(
                new GeneralRequest(),
                deadline: DateTime.UtcNow.Add(CallTimeout));
            return response.Ranking.OrderBy(m => m.ModelName, StringComparer.Ordinal).ToList();
        }
        catch (RpcException ex)
        {
            Console.WriteLine(RpcErrorMessage.For(ex));
            return null;
        }
    }

    private static string? ChooseModel(List<ModelStatistics> catalog)
    {
        Console.WriteLine("\n--- Modelos ---");
        if (catalog.Count == 0)
        {
            Console.WriteLine("Todavía no hay modelos con estadísticas.");
            Pause();
            return null;
        }

        for (int i = 0; i < catalog.Count; i++)
            Console.WriteLine($"{i + 1}. {catalog[i].ModelName}{Mark(catalog[i])}");
        Console.WriteLine("0. Volver");

        while (true)
        {
            Console.Write("Modelo: ");
            string? input = Console.ReadLine()?.Trim();
            if (input == null || input == "0")
                return null;
            if (int.TryParse(input, out int option) && option >= 1 && option <= catalog.Count)
                return catalog[option - 1].ModelName;
            Console.WriteLine("Opción inválida.");
        }
    }

    private static string Mark(ModelStatistics model) =>
        !model.HasIsActive ? " (sin datos del vehículo)" : model.IsActive ? "" : " (inactivo)";

    private async Task<bool> WatchAsync(string modelName)
    {
        using var cancellation = new CancellationTokenSource();
        using var call = _client.WatchModel(
            new ModelRequest { ModelName = modelName },
            cancellationToken: cancellation.Token);

        var reading = Task.Run(async () =>
        {
            try
            {
                await foreach (ModelStatistics model in call.ResponseStream.ReadAllAsync(cancellation.Token))
                    Draw(model);
                Console.WriteLine("\nEl servicio cerró la suscripción.");
            }
            catch (Exception ex) when (cancellation.IsCancellationRequested
                && ex is OperationCanceledException or RpcException { StatusCode: StatusCode.Cancelled })
            {
                return true;
            }
            catch (RpcException ex)
            {
                Console.WriteLine($"\n{RpcErrorMessage.For(ex)}");
            }
            Console.Write("Presione Enter para volver al menú...");
            return false;
        });

        string? input = Console.ReadLine();
        cancellation.Cancel();
        bool streamAlive = await reading;
        return streamAlive && input != null && input.Trim() != "0";
    }

    private static void Draw(ModelStatistics model)
    {
        if (!Console.IsOutputRedirected)
            Console.Clear();
        Console.WriteLine($"=== {model.ModelName} (en vivo) ===");
        Console.WriteLine($"Estado: {StatisticsFormat.Status(model)}");
        Console.WriteLine($"Reservas confirmadas: {model.ConfirmedReservations}");
        Console.WriteLine($"Ventas: {model.Sales}");
        Console.WriteLine($"Facturación: {StatisticsFormat.Money(model.Revenue)}");
        Console.WriteLine($"Última actualización: {DateTime.Now:HH:mm:ss}");
        Console.WriteLine("\nEnter: cambiar de modelo | 0 + Enter: volver al menú");
    }
}
