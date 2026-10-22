using System.Runtime.InteropServices;
using Edison.Server.Configuration;
using Edison.Server.Network;

using var shutdown = new CancellationTokenSource();
ConsoleCancelEventHandler onCancel = (_, args) =>
{
    args.Cancel = true;
    shutdown.Cancel();
};
Console.CancelKeyPress += onCancel;
using var termination = OperatingSystem.IsWindows() ? null :
    PosixSignalRegistration.Create(PosixSignal.SIGTERM, context =>
    {
        context.Cancel = true;
        shutdown.Cancel();
    });

try
{
    TcpServer server = new TcpServer();
    await server.StartAsync(ServerConfig.Port, ServerConfig.ImagesFolder, ServerConfig.LoadSampleData, shutdown.Token);
    Console.WriteLine("Servidor cerrado.");
}
catch (System.Net.Sockets.SocketException ex)
{
    Console.Error.WriteLine($"No se pudo ejecutar el servidor: {ex.Message}");
    Environment.ExitCode = 1;
}
finally
{
    Console.CancelKeyPress -= onCancel;
}
