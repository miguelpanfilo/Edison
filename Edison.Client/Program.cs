using Edison.Client.Network;
using Edison.Client.UI;

ClienteTcp client = new ClienteTcp();
client.Connect("127.0.0.1", 5000);

MainMenu menu = new MainMenu(client);
menu.Show();

client.Disconnect();
