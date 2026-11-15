using System.Runtime.InteropServices;
using Edison.Common.Events;
using Edison.Messaging;
using Edison.Receipts;
using Edison.Receipts.Configuration;

const string SalesQueue = "comprobantes.ventas";

using CancellationTokenSource shutdown = new CancellationTokenSource();
using PosixSignalRegistration sigint = PosixSignalRegistration.Create(PosixSignal.SIGINT, Stop);
using PosixSignalRegistration sigterm = PosixSignalRegistration.Create(PosixSignal.SIGTERM, Stop);

SaleReceiptWriter writer = new SaleReceiptWriter(ReceiptsConfig.ReceiptsFolder);
var consumer = new EventConsumer<SaleEventPayload>(ReceiptsConfig.RabbitHost, ReceiptsConfig.RabbitPort,
    ReceiptsConfig.RabbitUser, ReceiptsConfig.RabbitPassword, SalesQueue, "edison-comprobantes", HandleSaleAsync);

Console.WriteLine($"Servidor de comprobantes de venta. Carpeta: '{writer.Folder}'. Ctrl+C para cerrar.");
await consumer.RunAsync(shutdown.Token);
Console.WriteLine("Servidor de comprobantes cerrado.");

async Task HandleSaleAsync(EventMessage<SaleEventPayload> message, CancellationToken cancellationToken)
{
    bool created = await writer.WriteAsync(message.Payload, cancellationToken);
    string path = writer.PathFor(message.Payload.SaleId);
    Console.WriteLine(created
        ? $"Comprobante '{path}' generado (evento {message.EventId})."
        : $"El comprobante '{path}' ya existía con el mismo contenido: el evento {message.EventId} se confirma como repetido.");
}

void Stop(PosixSignalContext context)
{
    context.Cancel = true;
    shutdown.Cancel();
}
