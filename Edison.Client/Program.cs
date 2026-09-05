using Edison.Client.Network;
using Edison.Common.Protocol;

ClienteTcp client = new ClienteTcp();

client.Connect("127.0.0.1", 5000);
Console.WriteLine("Connected to server.");

Message request = new Message
{
    Header = "REQ",
    Cmd    = CommandCode.Login,
    Data   = string.Empty
};

Message response = client.SendAndReceive(request);
Console.WriteLine($"Response: {response.Header} | CMD: {response.Cmd} | Data: {response.Data}");

client.Disconnect();
Console.WriteLine("Disconnected.");
