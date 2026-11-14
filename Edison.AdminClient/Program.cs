using Edison.AdminClient.Configuration;
using Edison.Grpc.Statistics;
using Grpc.Net.Client;

using GrpcChannel channel = GrpcChannel.ForAddress(AdminConfig.StatisticsGrpcUrl);
var client = new Statistics.StatisticsClient(channel);

Console.WriteLine("*** EDISON - Administración ***");
Console.WriteLine($"Servicio de estadísticas: {AdminConfig.StatisticsGrpcUrl}");
