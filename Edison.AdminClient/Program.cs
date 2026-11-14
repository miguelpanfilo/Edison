using Edison.AdminClient.Configuration;
using Edison.AdminClient.UI;
using Edison.Grpc.Statistics;
using Grpc.Net.Client;

using GrpcChannel channel = GrpcChannel.ForAddress(AdminConfig.StatisticsGrpcUrl);
var client = new Statistics.StatisticsClient(channel);

Console.WriteLine($"Servicio de estadísticas: {AdminConfig.StatisticsGrpcUrl}");

AdminMenu menu = new AdminMenu(client);
await menu.ShowAsync();
