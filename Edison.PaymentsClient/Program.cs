using Edison.PaymentsClient.Api;
using Edison.PaymentsClient.Configuration;
using Edison.PaymentsClient.UI;

Console.WriteLine($"Servidor principal: {PaymentsClientConfig.PrincipalUrl}");
Console.WriteLine($"Servidor de pagos: {PaymentsClientConfig.PaymentsUrl}");

var session = new Session();
using var api = new EdisonApi(session);
await new MainMenu(api, session).ShowAsync();
