using Edison.Server.Persistence;
using Edison.Server.Configuration;
using Edison.Server.Network;
using MySqlConnector;

if (!string.IsNullOrEmpty(ServerConfig.DbConnectionString))
{
    Console.WriteLine("Verificando conexión a base de datos...");
    try
    {
        DatabaseConnection db = new DatabaseConnection(ServerConfig.DbConnectionString);
        using MySqlConnection conn = db.Open();
        using MySqlCommand cmd = new MySqlCommand("SELECT 1", conn);
        cmd.ExecuteScalar();
        Console.WriteLine("Conexión a base de datos OK.");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error al conectar a base de datos: {ex.Message}");
        return;
    }
}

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
