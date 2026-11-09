using System.Text.Json;
using Edison.Common.Events;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Edison.Messaging;

public class EventConsumer<TPayload>
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);

    // Same arguments as rabbitmq/definitions.json; dead-letter and delivery-limit come from broker policies.
    private static readonly Dictionary<string, object?> QueueArguments = new() { { "x-queue-type", "quorum" } };

    private readonly ConnectionFactory _factory;
    private readonly string _queue;
    private readonly Func<EventMessage<TPayload>, CancellationToken, Task> _handler;

    public EventConsumer(string host, int port, string user, string password, string queue, string clientName,
        Func<EventMessage<TPayload>, CancellationToken, Task> handler)
    {
        _factory = new ConnectionFactory
        {
            HostName = host,
            Port = port,
            UserName = user,
            Password = password,
            ClientProvidedName = clientName,
            AutomaticRecoveryEnabled = false
        };
        _queue = queue;
        _handler = handler;
    }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await using IConnection connection = await _factory.CreateConnectionAsync(cancellationToken);
                await using IChannel channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);
                await ConsumeAsync(connection, channel, cancellationToken);
                Console.WriteLine($"Consumidor de '{_queue}' desconectado de RabbitMQ. Reintento en {RetryDelay.TotalSeconds} s.");
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Consumidor de '{_queue}' sin conexión a RabbitMQ: {ex.Message.TrimEnd('.')}. Reintento en {RetryDelay.TotalSeconds} s.");
            }

            if (!await WaitAsync(RetryDelay, cancellationToken))
                break;
        }
        Console.WriteLine($"Consumidor de '{_queue}' detenido.");
    }

    private async Task ConsumeAsync(IConnection connection, IChannel channel, CancellationToken cancellationToken)
    {
        await channel.QueueDeclareAsync(_queue, durable: true, exclusive: false, autoDelete: false,
            arguments: QueueArguments, cancellationToken: cancellationToken);
        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false, cancellationToken);

        var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.ConnectionShutdownAsync += (_, _) =>
        {
            closed.TrySetResult();
            return Task.CompletedTask;
        };
        channel.ChannelShutdownAsync += (_, _) =>
        {
            closed.TrySetResult();
            return Task.CompletedTask;
        };

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += (_, delivery) => HandleDeliveryAsync(channel, delivery, cancellationToken);
        await channel.BasicConsumeAsync(_queue, autoAck: false, consumer, cancellationToken);
        Console.WriteLine($"Consumidor de '{_queue}' conectado a RabbitMQ.");

        await closed.Task.WaitAsync(cancellationToken);
    }

    private async Task HandleDeliveryAsync(IChannel channel, BasicDeliverEventArgs delivery, CancellationToken cancellationToken)
    {
        EventMessage<TPayload> message;
        try
        {
            message = EventCodec.Deserialize<TPayload>(delivery.Body.Span);
        }
        catch (JsonException ex)
        {
            // Retrying cannot fix a message that breaks the contract: it goes straight to the dead-letter queue.
            Console.WriteLine($"Mensaje {delivery.BasicProperties.MessageId} inválido en '{_queue}': {ex.Message.TrimEnd('.')}. Se envía a la cola de errores.");
            await channel.BasicRejectAsync(delivery.DeliveryTag, requeue: false);
            return;
        }

        try
        {
            await _handler(message, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Without an ack the broker redelivers the message after the channel closes.
            return;
        }
        catch (Exception ex)
        {
            // The queue counts the redelivery; after its delivery-limit the broker moves the message to the dead-letter queue.
            Console.WriteLine($"Error al procesar el evento {message.EventId} ({message.EventType}) de '{_queue}': {ex.Message.TrimEnd('.')}. Se reintenta.");
            await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: true);
            return;
        }

        await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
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
