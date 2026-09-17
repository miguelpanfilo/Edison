using Edison.Client.Network;
using Edison.Client.UI;

TcpClient client = new TcpClient();
client.Connect("127.0.0.1", 5000);

MainMenu menu = new MainMenu(client);
menu.Show();

client.Disconnect();
