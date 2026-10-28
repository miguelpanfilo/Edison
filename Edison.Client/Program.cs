using Edison.Client.Configuration;
using Edison.Client.Network;
using Edison.Client.UI;

TcpClient client = new TcpClient();

try
{
    await client.ConnectAsync(ClientConfig.ServerIp, ClientConfig.ServerPort);

    MainMenu menu = new MainMenu(client);
    await menu.ShowAsync();
}
catch (System.Net.Sockets.SocketException)
{
    Console.WriteLine("\nNo se pudo conectar al servidor. Verificá que esté en ejecución.");
    Console.WriteLine("Presioná cualquier tecla para salir...");
    Console.ReadKey();
}
catch (IOException)
{
    Console.WriteLine("\nSe perdió la conexión con el servidor.");
    Console.WriteLine("Presioná cualquier tecla para salir...");
    Console.ReadKey();
}
finally
{
    client.Disconnect();
}
