using Edison.Server.Configuration;
using Edison.Server.Network;

using var shutdown = new CancellationTokenSource();
try
{
    TcpServer server = new TcpServer();
    Task serverTask = server.StartAsync(ServerConfig.Port, ServerConfig.ImagesFolder, ServerConfig.LoadSampleData, shutdown.Token);
    if (serverTask.IsFaulted)
        await serverTask;

    Console.WriteLine("Escriba 'salir' para cerrar el servidor.");
    while (true)
    {
        string? input = Console.ReadLine();
        if (string.Equals(input?.Trim(), "salir", StringComparison.OrdinalIgnoreCase))
            break;
    }

    Console.WriteLine("Cerrando conexiones activas...");
    shutdown.Cancel();
    await serverTask;
    Console.WriteLine("Servidor cerrado.");
}
catch (System.Net.Sockets.SocketException ex)
{
    Console.Error.WriteLine($"No se pudo ejecutar el servidor: {ex.Message}");
    Environment.ExitCode = 1;
}
