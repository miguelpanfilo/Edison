using Edison.Server.Configuration;
using Edison.Server.Network;

TcpServer server = new TcpServer();
try
{
    server.Start(ServerConfig.Port, ServerConfig.ImagesFolder, ServerConfig.LoadSampleData);
}
catch (System.Net.Sockets.SocketException ex)
{
    Console.WriteLine($"\nNo se pudo iniciar el servidor: {ex.Message}");
    Console.WriteLine("Presioná cualquier tecla para salir...");
    Console.ReadKey();
    return;
}

Console.WriteLine("Escriba 'salir' para cerrar el servidor.");

while (true)
{
    string? input = Console.ReadLine();
    if (string.Equals(input?.Trim(), "salir", StringComparison.OrdinalIgnoreCase))
        break;
}

Console.WriteLine("Cerrando conexiones activas...");
server.ShutdownAll();
server.Stop();
Console.WriteLine("Servidor cerrado.");
