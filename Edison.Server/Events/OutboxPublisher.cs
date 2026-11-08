using System.Data.Common;
using System.Text;
using Edison.Server.Persistence;
using Edison.Server.Persistence.Interfaces;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;

namespace Edison.Server.Events;

public class OutboxPublisher
{
    private const int BatchSize = 50;
    private static readonly TimeSpan IdleDelay = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan PublishTimeout = TimeSpan.FromSeconds(10);

    // Tracking makes BasicPublishAsync wait for the broker's ack and fail on nack or basic.return.
    private static readonly CreateChannelOptions ConfirmedChannel =
        new(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true);

    private readonly IOutboxRepository _outbox;
    private readonly ConnectionFactory _factory;

    public OutboxPublisher(IOutboxRepository outbox, string host, int port, string user, string password)
    {
        _outbox = outbox;
        _factory = new ConnectionFactory
        {
            HostName = host,
            Port = port,
            UserName = user,
            Password = password,
            ClientProvidedName = "edison-server-outbox",
            AutomaticRecoveryEnabled = false
        };
    }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await using IConnection connection = await _factory.CreateConnectionAsync(cancellationToken);
                Console.WriteLine("Publicador de eventos conectado a RabbitMQ.");
                await PublishPendingAsync(connection, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Publicador de eventos sin conexión a RabbitMQ: {ex.Message.TrimEnd('.')}. Reintento en {RetryDelay.TotalSeconds} s.");
                if (!await WaitAsync(RetryDelay, cancellationToken))
                    break;
            }
        }
        Console.WriteLine("Publicador de eventos detenido.");
    }

    private async Task PublishPendingAsync(IConnection connection, CancellationToken cancellationToken)
    {
        IChannel channel = await connection.CreateChannelAsync(ConfirmedChannel, cancellationToken);
        try
        {
            while (true)
            {
                try
                {
                    IReadOnlyList<OutboxMessage> pending = await _outbox.GetPendingAsync(BatchSize);
                    foreach (OutboxMessage message in pending)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        if (channel.IsClosed)
                        {
                            await channel.DisposeAsync();
                            channel = await connection.CreateChannelAsync(ConfirmedChannel, cancellationToken);
                        }
                        await TryPublishAsync(connection, channel, message, cancellationToken);
                    }

                    if (pending.Count < BatchSize)
                        await Task.Delay(IdleDelay, cancellationToken);
                }
                catch (DbException ex)
                {
                    // The database is down, not the broker: keep the RabbitMQ connection and retry.
                    Console.WriteLine($"Publicador de eventos sin acceso a la base: {ex.Message.TrimEnd('.')}. Reintento en {RetryDelay.TotalSeconds} s.");
                    await Task.Delay(RetryDelay, cancellationToken);
                }
            }
        }
        finally
        {
            await channel.DisposeAsync();
        }
    }

    private async Task TryPublishAsync(IConnection connection, IChannel channel, OutboxMessage message, CancellationToken cancellationToken)
    {
        var properties = new BasicProperties
        {
            Persistent = true,
            MessageId = message.EventId.ToString(),
            Type = message.EventType,
            ContentType = "application/json"
        };

        using var publishTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        publishTimeout.CancelAfter(PublishTimeout);
        try
        {
            await channel.BasicPublishAsync(message.Exchange, string.Empty, mandatory: true, properties,
                Encoding.UTF8.GetBytes(message.Payload), publishTimeout.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // The broker keeps the connection but does not confirm: the event stays pending and the connection is rebuilt.
            await RecordFailureAsync(message, $"El broker no confirmó en {PublishTimeout.TotalSeconds} s.");
            throw new TimeoutException("RabbitMQ no confirma las publicaciones.");
        }
        catch (PublishException ex)
        {
            string error = ex is PublishReturnException returned
                ? $"Sin ruta en el exchange '{returned.Exchange}': {returned.ReplyText}."
                : "El broker no confirmó el mensaje.";
            await RecordFailureAsync(message, error);
            return;
        }
        catch (OperationInterruptedException ex) when (connection.IsOpen)
        {
            // The broker closed only the channel (for example, the exchange does not exist); the next message gets a new one.
            await RecordFailureAsync(message, ex.ShutdownReason?.ReplyText ?? ex.Message);
            return;
        }

        await _outbox.MarkSentAsync(message.Id, DateTime.Now);
    }

    // The retry is scheduled per event, so a failing event does not hold back the ones after it.
    private async Task RecordFailureAsync(OutboxMessage message, string error)
    {
        await _outbox.RecordFailureAsync(message.Id, error, DateTime.Now + RetryDelay);
        Console.WriteLine($"Evento {message.EventId} ({message.EventType}) queda pendiente: {error}");
    }

    private static async Task<bool> WaitAsync(TimeSpan delay, CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(delay, cancellationToken);
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }
}
