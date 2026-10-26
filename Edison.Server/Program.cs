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
