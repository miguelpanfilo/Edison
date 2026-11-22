using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Edison.PaymentsClient.Api;
using Edison.PaymentsClient.Configuration;

namespace Edison.PaymentsClient.UI;

public class LiveCatalogView
{
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan CloseTimeout = TimeSpan.FromSeconds(5);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private const int ChangesShown = 5;

    private readonly Session _session;
    private readonly Dictionary<string, LiveItem> _items = new(StringComparer.OrdinalIgnoreCase);
    private readonly Queue<string> _changes = new();
    private int _applied;
    private int _discarded;
    private DateTime? _lastUpdate;
    private volatile bool _closedByClient;

    public LiveCatalogView(Session session)
    {
        _session = session;
    }

    public async Task ShowAsync()
    {
        _items.Clear();
        _changes.Clear();
        _applied = 0;
        _discarded = 0;
        _lastUpdate = null;
        _closedByClient = false;

        using var socket = new ClientWebSocket();
        socket.Options.SetRequestHeader("Authorization", $"Bearer {_session.Token}");
        socket.Options.CollectHttpResponseDetails = true;

        if (!await ConnectAsync(socket))
        {
            MainMenu.Pause();
            return;
        }

        using var cancellation = new CancellationTokenSource();
        Task reading = ReadAsync(socket, cancellation.Token);
        await SendAsync(socket, "{\"type\":\"subscribe\"}", cancellation.Token);

        Console.ReadLine();

        _closedByClient = true;
        await CloseAsync(socket, reading);
        cancellation.Cancel();
        await reading;
    }

    private async Task<bool> ConnectAsync(ClientWebSocket socket)
    {
        using var timeout = new CancellationTokenSource(ConnectTimeout);
        try
        {
            await socket.ConnectAsync(PaymentsClientConfig.CatalogSocketUrl, timeout.Token);
            return true;
        }
        catch (Exception ex) when (ex is WebSocketException or OperationCanceledException)
        {
            if (socket.HttpStatusCode == HttpStatusCode.Unauthorized)
            {
                _session.End();
                Console.WriteLine("La sesión venció o no es válida. Inicie sesión de nuevo.");
            }
            else
            {
                Console.WriteLine($"No se pudo abrir el WebSocket {PaymentsClientConfig.CatalogSocketUrl}.");
            }
            return false;
        }
    }

    private static async Task SendAsync(ClientWebSocket socket, string text, CancellationToken cancellationToken)
    {
        try
        {
            await socket.SendAsync(Encoding.UTF8.GetBytes(text), WebSocketMessageType.Text, endOfMessage: true,
                cancellationToken);
        }
        catch (WebSocketException)
        {
            // La tarea de lectura informa el corte de la conexión.
        }
    }

    // Enviar close y esperar el close del servidor completa el handshake de cierre con 1000.
    // Se usa CloseOutputAsync porque la lectura sigue pendiente y es la que recibe la respuesta.
    private static async Task CloseAsync(ClientWebSocket socket, Task reading)
    {
        if (socket.State != WebSocketState.Open)
            return;
        using var timeout = new CancellationTokenSource(CloseTimeout);
        try
        {
            await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "Cliente cerrado", timeout.Token);
            await reading.WaitAsync(timeout.Token);
        }
        catch (Exception ex) when (ex is WebSocketException or OperationCanceledException or TimeoutException)
        {
        }
    }

    private async Task ReadAsync(ClientWebSocket socket, CancellationToken cancellationToken)
    {
        try
        {
            while (true)
            {
                string? text = await ReceiveTextAsync(socket, cancellationToken);
                if (text == null)
                    break;
                if (Apply(text))
                    Draw();
            }
            if (!_closedByClient)
                Lost($"El servidor cerró la conexión ({(int?)socket.CloseStatus} {socket.CloseStatusDescription}).");
        }
        catch (OperationCanceledException)
        {
        }
        catch (WebSocketException)
        {
            Lost("Se perdió la conexión con el servidor.");
        }
    }

    private static void Lost(string message)
    {
        Console.WriteLine($"\n{message}");
        Console.Write("Presione Enter para volver al menú...");
    }

    private static async Task<string?> ReceiveTextAsync(ClientWebSocket socket, CancellationToken cancellationToken)
    {
        byte[] buffer = new byte[4096];
        using var message = new MemoryStream();
        WebSocketReceiveResult result;
        do
        {
            result = await socket.ReceiveAsync(buffer, cancellationToken);
            if (result.MessageType == WebSocketMessageType.Close)
                return null;
            message.Write(buffer, 0, result.Count);
        } while (!result.EndOfMessage);

        return Encoding.UTF8.GetString(message.GetBuffer(), 0, (int)message.Length);
    }

    private bool Apply(string text)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(text);
            JsonElement root = document.RootElement;
            switch (root.GetProperty("type").GetString())
            {
                case "snapshot":
                    foreach (LiveItem item in root.GetProperty("items").Deserialize<List<LiveItem>>(JsonOptions)!)
                        Merge(item, logChange: false);
                    break;
                case "catalogChanged":
                    Merge(root.Deserialize<LiveItem>(JsonOptions)!, logChange: true);
                    break;
                default:
                    return false;
            }
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            return false;
        }
        _lastUpdate = DateTime.Now;
        return true;
    }

    // Un dato se aplica solo si su versión es mayor que la conocida: un mensaje viejo no pisa uno nuevo.
    private void Merge(LiveItem item, bool logChange)
    {
        _items.TryGetValue(item.ModelName, out LiveItem? known);
        if (known != null && item.Version <= known.Version)
        {
            _discarded++;
            return;
        }
        _items[item.ModelName] = item;
        _applied++;

        if (!logChange)
            return;
        _changes.Enqueue($"{DateTime.Now:HH:mm:ss}  {item.ModelName}: {Describe(known, item)}");
        if (_changes.Count > ChangesShown)
            _changes.Dequeue();
    }

    private static string Describe(LiveItem? known, LiveItem item)
    {
        if (!item.IsActive)
            return "dado de baja";
        if (known == null || !known.IsActive)
            return $"dado de alta, {Format.Money(item.Price)}, {item.AvailableUnits} disponibles";

        List<string> changes = new();
        if (item.Price != known.Price)
            changes.Add($"precio {Format.Money(known.Price)} → {Format.Money(item.Price)}");
        if (item.AvailableUnits != known.AvailableUnits)
            changes.Add($"disponibles {known.AvailableUnits} → {item.AvailableUnits}");
        return changes.Count > 0 ? string.Join(", ", changes) : "modificado";
    }

    private void Draw()
    {
        if (!Console.IsOutputRedirected)
            Console.Clear();
        Console.WriteLine("=== Catálogo (en vivo) ===");
        List<LiveItem> active = _items.Values.Where(i => i.IsActive)
            .OrderBy(i => i.ModelName, StringComparer.OrdinalIgnoreCase).ToList();
        if (active.Count == 0)
        {
            Console.WriteLine("No hay modelos disponibles.");
        }
        else
        {
            Console.WriteLine($"{"Modelo",-30} {"Precio",14} {"Disponibles",12}");
            foreach (LiveItem item in active)
                Console.WriteLine($"{item.ModelName,-30} {Format.Money(item.Price),14} {item.AvailableUnits,12}");
        }

        Console.WriteLine("\nÚltimos cambios");
        if (_changes.Count == 0)
            Console.WriteLine("(todavía ninguno)");
        foreach (string change in _changes)
            Console.WriteLine(change);

        Console.WriteLine($"\nÚltima actualización: {_lastUpdate:HH:mm:ss} | aplicadas: {_applied} | descartadas por versión: {_discarded}");
        Console.WriteLine("Enter: volver al menú");
    }

    private record LiveItem(string ModelName, int Price, int AvailableUnits, bool IsActive, long Version);
}
