using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using Edison.Common.Models;
using Edison.Server.Events;
using Edison.Server.Persistence.Interfaces;

namespace Edison.Server.WebSockets;

public class CatalogSocketHub
{
    private const int ReceiveBufferSize = 1024;
    private const int MaxMessageBytes = 4 * 1024;
    private const int PendingMessagesLimit = 256;
    private static readonly TimeSpan CloseTimeout = TimeSpan.FromSeconds(5);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IVehicleRepository _vehicleRepository;
    private readonly ConcurrentDictionary<Guid, Subscriber> _subscribers = new();

    public CatalogSocketHub(IVehicleRepository vehicleRepository, CatalogChangeNotifier notifier)
    {
        _vehicleRepository = vehicleRepository;
        notifier.Changed += Publish;
    }

    public async Task HandleAsync(WebSocket socket, CancellationToken cancellationToken)
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Guid id = Guid.NewGuid();
        var subscriber = new Subscriber(socket, Channel.CreateBounded<string>(PendingMessagesLimit));
        Task sendTask = SendLoopAsync(subscriber, cancellation.Token);
        WebSocketCloseStatus closeStatus = WebSocketCloseStatus.NormalClosure;
        Console.WriteLine($"WebSocket de catálogo {id} conectado.");
        try
        {
            while (true)
            {
                (string? text, WebSocketCloseStatus? rejection) = await ReceiveTextAsync(socket, cancellation.Token);
                if (rejection.HasValue)
                    closeStatus = rejection.Value;
                if (text is null)
                    break;
                await HandleMessageAsync(id, subscriber, text);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (WebSocketException)
        {
        }
        finally
        {
            _subscribers.TryRemove(id, out _);
            subscriber.Outbox.Writer.TryComplete();
            cancellation.CancelAfter(CloseTimeout);
            await sendTask;
            await CloseAsync(socket, closeStatus, cancellation.Token);
            Console.WriteLine($"WebSocket de catálogo {id} desconectado. Suscriptos: {_subscribers.Count}.");
        }
    }

    private async Task HandleMessageAsync(Guid id, Subscriber subscriber, string text)
    {
        if (ReadType(text) != "subscribe")
        {
            Enqueue(subscriber, new ErrorMessage("error", "invalid_message",
                "Mensaje no reconocido. El único tipo admitido es subscribe."));
            return;
        }

        // Registrar antes de leer evita perder un cambio confirmado entre la lectura y el alta.
        _subscribers[id] = subscriber;
        IReadOnlyList<VehicleDto> vehicles = await _vehicleRepository.GetAllAsync();
        Enqueue(subscriber, new SnapshotMessage("snapshot", vehicles.Select(ToItem).ToList()));
    }

    private void Publish(CatalogChange change)
    {
        string message = JsonSerializer.Serialize(new CatalogChangedMessage("catalogChanged", change.ModelName,
            change.Price, change.Available, change.IsActive, change.Version), JsonOptions);
        foreach (Subscriber subscriber in _subscribers.Values)
            Enqueue(subscriber, message);
    }

    private static void Enqueue<T>(Subscriber subscriber, T message)
    {
        Enqueue(subscriber, JsonSerializer.Serialize(message, JsonOptions));
    }

    private static void Enqueue(Subscriber subscriber, string message)
    {
        if (!subscriber.Outbox.Writer.TryWrite(message) && subscriber.Socket.State == WebSocketState.Open)
            subscriber.Socket.Abort();
    }

    private static async Task SendLoopAsync(Subscriber subscriber, CancellationToken cancellationToken)
    {
        try
        {
            await foreach (string message in subscriber.Outbox.Reader.ReadAllAsync(cancellationToken))
            {
                await subscriber.Socket.SendAsync(Encoding.UTF8.GetBytes(message), WebSocketMessageType.Text,
                    endOfMessage: true, cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (WebSocketException)
        {
        }
        catch (ObjectDisposedException)
        {
        }
    }

    private static async Task<(string? Text, WebSocketCloseStatus? Rejection)> ReceiveTextAsync(WebSocket socket,
        CancellationToken cancellationToken)
    {
        byte[] buffer = new byte[ReceiveBufferSize];
        using var message = new MemoryStream();
        ValueWebSocketReceiveResult result;
        do
        {
            result = await socket.ReceiveAsync(buffer.AsMemory(), cancellationToken);
            if (result.MessageType == WebSocketMessageType.Close)
                return (null, null);
            if (result.MessageType != WebSocketMessageType.Text)
                return (null, WebSocketCloseStatus.InvalidMessageType);
            if (message.Length + result.Count > MaxMessageBytes)
                return (null, WebSocketCloseStatus.MessageTooBig);
            message.Write(buffer, 0, result.Count);
        } while (!result.EndOfMessage);

        return (Encoding.UTF8.GetString(message.GetBuffer(), 0, (int)message.Length), null);
    }

    private static async Task CloseAsync(WebSocket socket, WebSocketCloseStatus status,
        CancellationToken cancellationToken)
    {
        if (socket.State is not (WebSocketState.Open or WebSocketState.CloseReceived))
            return;
        try
        {
            await socket.CloseAsync(status, null, cancellationToken);
        }
        catch (OperationCanceledException)
        {
        }
        catch (WebSocketException)
        {
        }
    }

    private static string? ReadType(string text)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(text);
            return document.RootElement.ValueKind == JsonValueKind.Object
                   && document.RootElement.TryGetProperty("type", out JsonElement type)
                   && type.ValueKind == JsonValueKind.String
                ? type.GetString()
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static CatalogItem ToItem(VehicleDto vehicle)
    {
        return new CatalogItem(vehicle.ModelName, vehicle.Price, vehicle.Stock - vehicle.ReservedUnits,
            vehicle.IsActive, vehicle.Version);
    }

    private record Subscriber(WebSocket Socket, Channel<string> Outbox);

    private record CatalogItem(string ModelName, int Price, int AvailableUnits, bool IsActive, long Version);

    private record SnapshotMessage(string Type, IReadOnlyList<CatalogItem> Items);

    private record CatalogChangedMessage(string Type, string ModelName, int Price, int AvailableUnits, bool IsActive,
        long Version);

    private record ErrorMessage(string Type, string Code, string Message);
}
