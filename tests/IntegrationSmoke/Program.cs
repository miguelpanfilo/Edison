using System.Net;
using System.Net.Sockets;
using System.Text;
using Edison.Client.Services;
using Edison.Common.Models;
using Edison.Common.Protocol;
using Edison.Server.Network;
using ClientTcp = Edison.Client.Network.TcpClient;

static void Check(bool condition, string name)
{
    if (!condition) throw new Exception(name);
}
static StatusCode Login(ClientTcp client, string username)
{
    var response = client.SendAndReceive(new Message
    {
        Header = "REQ", Cmd = CommandCode.Login,
        Data = FieldEncoder.EncodeText(username) + FieldEncoder.EncodeText("demo1234")
    });
    return (StatusCode)FieldDecoder.DecodeInt(new StringReader(response.Data));
}

using var probe = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
probe.Bind(new IPEndPoint(IPAddress.Loopback, 0));
int port = ((IPEndPoint)probe.LocalEndPoint!).Port;
probe.Close();

var server = new TcpServer();
string imagesFolder = Path.Combine(Path.GetTempPath(), "edison-smoke-" + Guid.NewGuid().ToString("N"));
server.Start(port, imagesFolder, loadSampleData: true);
var clients = Enumerable.Range(0, 3).Select(_ => new ClientTcp()).ToArray();
foreach (var client in clients) client.Connect("127.0.0.1", port);
try
{
    Check(Login(clients[0], "demo1") == StatusCode.Ok, "login demo1");
    Check(Login(clients[1], "demo2") == StatusCode.Ok, "login demo2");
    Check(Login(clients[2], "demo3") == StatusCode.Ok, "login demo3");
    var seed = new VehicleClientService(clients[2]);
    Check(seed.GetDetail("BYD Dolphin").Status == StatusCode.Ok, "seeded vehicle");

    var gate = new ManualResetEventSlim();
    var errors = new Exception?[3];
    var threads = new Thread[3];
    threads[0] = new Thread(() => {
        try {
            gate.Wait();
            var result = new ReservationClientService(clients[0]).RequestReservation("BYD Dolphin");
            Check(result.Status == StatusCode.Ok, "client A reservation");
        } catch (Exception ex) { errors[0] = ex; }
    });
    threads[1] = new Thread(() => {
        try {
            gate.Wait();
            var result = new VehicleClientService(clients[1]).Add(new VehicleDto {
                ModelName = "Nissan Leaf", Description = "Prueba concurrente", Price = 25000,
                PromisedDeliveryDate = new DateTime(2027, 4, 15), Stock = 2
            });
            Check(result == StatusCode.Ok, "client B add");
        } catch (Exception ex) { errors[1] = ex; }
    });
    threads[2] = new Thread(() => {
        try {
            gate.Wait();
            var result = new VehicleClientService(clients[2]).Filter(
                new VehicleFilter { MaxPrice = 50000, OnlyAvailable = true }, out var vehicles);
            Check(result == StatusCode.Ok && vehicles.Count >= 3, "client C filter");
        } catch (Exception ex) { errors[2] = ex; }
    });
    foreach (var thread in threads) thread.Start();
    gate.Set();
    foreach (var thread in threads) thread.Join();
    foreach (var error in errors) if (error != null) throw error;

    var demo1History = new HistoryClientService(clients[0]).GetHistory();
    var demo2History = new HistoryClientService(clients[1]).GetHistory();
    var demo3History = new HistoryClientService(clients[2]).GetHistory();
    Check(demo1History.Status == StatusCode.Ok &&
          demo1History.Activities!.All(a => a.Username == "demo1") &&
          demo1History.Activities!.Any(a => a.ActivityType == "RequestReservation"), "demo1 history isolation");
    Check(demo2History.Status == StatusCode.Ok &&
          demo2History.Activities!.All(a => a.Username == "demo2") &&
          demo2History.Activities!.Any(a => a.ActivityType == "AddVehicle"), "demo2 history isolation");
    Check(demo3History.Status == StatusCode.Ok &&
          demo3History.Activities!.All(a => a.Username == "demo3"), "demo3 history isolation");

    var malformed = clients[2].SendAndReceive(new Message {
        Header = "REQ", Cmd = CommandCode.RegisterUser, Data = "ABCD"
    });
    Check((StatusCode)FieldDecoder.DecodeInt(new StringReader(malformed.Data)) == StatusCode.InvalidData,
        "error response");
    Check(new VehicleClientService(clients[2]).Filter(
        new VehicleFilter { ModelName = "Nissan", OnlyAvailable = true }, out var afterError) == StatusCode.Ok
        && afterError.Count == 1, "same connection recovered");

    clients[0].Disconnect();
    using var slowClient = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
    slowClient.Connect(IPAddress.Loopback, port);
    slowClient.Send(Encoding.ASCII.GetBytes("REQ20"));
    Check(new VehicleClientService(clients[1]).GetDetail("Nissan Leaf").Status == StatusCode.Ok,
        "client B while another request is incomplete");
    Check(new VehicleClientService(clients[2]).GetDetail("BYD Dolphin").Status == StatusCode.Ok,
        "client C while another request is incomplete");
    Console.WriteLine("OK: 3 clientes simultáneos, datos precargados, error recuperable y aislamiento de desconexión");
}
finally
{
    foreach (var client in clients) {
        try { client.Disconnect(); } catch { }
    }
    server.ShutdownAll();
    server.Stop();
    Directory.Delete(imagesFolder, recursive: true);
}
