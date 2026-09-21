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
    Console.WriteLine("\nLa conexión con el servidor se cerró inesperadamente.");
}
