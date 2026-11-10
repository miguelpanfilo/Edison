using Edison.Common.Events;
using RabbitMQ.Client;

namespace Edison.Statistics.Messaging;

public static class StatisticsQueues
{
    public const string Sales = "estadisticas.ventas";
    public const string Reservations = "estadisticas.reservas";
    public const string Vehicles = "estadisticas.vehiculos";

    // Same arguments as rabbitmq/definitions.json; dead-letter and delivery-limit come from broker policies.
    private static readonly Dictionary<string, object?> QueueArguments = new() { { "x-queue-type", "quorum" } };

    private static readonly (string Queue, string Exchange)[] Bindings =
    {
        (Sales, EventExchanges.Sales),
        (Reservations, EventExchanges.Reservations),
        (Vehicles, EventExchanges.Vehicles)
    };

    // Must finish before asking for the snapshot: from here on, every event published after the
    // snapshot is kept in the queues until the service consumes it.
    public static async Task DeclareAsync(ConnectionFactory factory, CancellationToken cancellationToken)
    {
        await using IConnection connection = await factory.CreateConnectionAsync(cancellationToken);
        await using IChannel channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);
        foreach ((string queue, string exchange) in Bindings)
        {
            await channel.QueueDeclareAsync(queue, durable: true, exclusive: false, autoDelete: false,
                arguments: QueueArguments, cancellationToken: cancellationToken);
            await channel.QueueBindAsync(queue, exchange, routingKey: "", cancellationToken: cancellationToken);
        }
    }
}
