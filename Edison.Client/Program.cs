using Edison.Client.Configuration;
using Edison.Client.Network;
using Edison.Client.UI;

TcpClient client = new TcpClient();

try
{
    client.Connect(ClientConfig.ServerIp, ClientConfig.ServerPort);

    MainMenu menu = new MainMenu(client);
    menu.Show();

    client.Disconnect();
}
catch (System.Net.Sockets.SocketException)
{
    Console.WriteLine("\nNo se pudo conectar al servidor. Verificá que esté en ejecución.");
    Console.WriteLine("Presioná cualquier tecla para salir...");
    Console.ReadKey();
}
