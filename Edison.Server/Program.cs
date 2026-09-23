using Edison.Server.Configuration;
using Edison.Server.Network;

TcpServer server = new TcpServer();
server.Start(ServerConfig.Port, ServerConfig.ImagesFolder, ServerConfig.LoadSampleData);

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
