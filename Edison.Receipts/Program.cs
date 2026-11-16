using System.Runtime.InteropServices;
using Edison.Common.Events;
using Edison.Messaging;
using Edison.Receipts;
using Edison.Receipts.Configuration;

const string SalesQueue = "comprobantes.ventas";

using CancellationTokenSource shutdown = new CancellationTokenSource();
using PosixSignalRegistration sigint = PosixSignalRegistration.Create(PosixSignal.SIGINT, Stop);
using PosixSignalRegistration sigterm = PosixSignalRegistration.Create(PosixSignal.SIGTERM, Stop);

// En Docker, MachineName es el ID corto del contenedor; el PID distingue instancias que corren en el mismo equipo.
string instance = $"{Environment.MachineName}-{Environment.ProcessId}";
TimeSpan delay = ReceiptsConfig.GenerationDelay;

SaleReceiptWriter writer = new SaleReceiptWriter(ReceiptsConfig.ReceiptsFolder);
SaleReceiptNotifier? notifier = ReceiptsConfig.NotificationUrl is null ? null : new SaleReceiptNotifier(ReceiptsConfig.NotificationUrl);
var consumer = new EventConsumer<SaleEventPayload>(ReceiptsConfig.RabbitHost, ReceiptsConfig.RabbitPort,
    ReceiptsConfig.RabbitUser, ReceiptsConfig.RabbitPassword, SalesQueue, $"edison-comprobantes-{instance}", HandleSaleAsync);

Console.WriteLine($"[{instance}] Servidor de comprobantes de venta. Carpeta: '{writer.Folder}'. Demora por comprobante: {delay.TotalSeconds} s. Ctrl+C para cerrar.");
Console.WriteLine(notifier is null
    ? $"[{instance}] Notificación externa de comprobantes desactivada."
    : $"[{instance}] Notificación externa de comprobantes activada: {notifier.Host}.");
await consumer.RunAsync(shutdown.Token);
Console.WriteLine($"[{instance}] Servidor de comprobantes cerrado.");

async Task HandleSaleAsync(EventMessage<SaleEventPayload> message, CancellationToken cancellationToken)
{
    Guid saleId = message.Payload.SaleId;
    Console.WriteLine($"[{instance}] Generando el comprobante de la venta {saleId} (evento {message.EventId}).");
    if (delay > TimeSpan.Zero)
        await Task.Delay(delay, cancellationToken);

    bool created = await writer.WriteAsync(message.Payload, cancellationToken);
    string path = writer.PathFor(saleId);
    Console.WriteLine(created
        ? $"[{instance}] Comprobante '{path}' generado (evento {message.EventId})."
        : $"[{instance}] El comprobante '{path}' ya existía con el mismo contenido: el evento {message.EventId} se confirma como repetido.");

    // También se notifica un evento repetido: si el worker se cayó entre guardar el TXT y notificar, la reentrega
    // completa el aviso. El destino puede recibir más de una notificación de la misma venta.
    if (notifier is not null)
        await notifier.NotifyAsync(message.Payload, message.EventId, Path.GetFileName(path), !created, instance, cancellationToken);
}

void Stop(PosixSignalContext context)
{
    context.Cancel = true;
    shutdown.Cancel();
}
