using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.RegularExpressions;
using Edison.Server.Configuration;
using Edison.Server.Grpc;
using Edison.Server.Network;
using Edison.Server.Persistence;
using Edison.Server.Persistence.Interfaces;
using Edison.Server.Services;
using Edison.Server.Services.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using MySqlConnector;

Console.WriteLine("Verificando conexión a base de datos...");
try
{
    DatabaseConnection dbCheck = new DatabaseConnection(ServerConfig.DbConnectionString);
    using MySqlConnection conn = dbCheck.Open();
    using MySqlCommand cmd = new MySqlCommand("SELECT 1", conn);
    cmd.ExecuteScalar();
    Console.WriteLine("Conexión a base de datos OK.");
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Error al conectar a base de datos: {ex.Message}");
    return;
}

JwtService jwtService = new JwtService();
DatabaseConnection restDb = new DatabaseConnection(ServerConfig.DbConnectionString);
IAuthService authService = new AuthService(new UserRepository(restDb));
DatabaseConnection grpcDb = new DatabaseConnection(ServerConfig.DbConnectionString);
IAuthorizationRepository authorizationRepo = new AuthorizationRepository(grpcDb);

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(opts =>
{
    opts.ListenAnyIP(ServerConfig.RestPort);
    opts.ListenAnyIP(ServerConfig.GrpcPort, listen => listen.Protocols = HttpProtocols.Http2);
});
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opts =>
    {
        opts.MapInboundClaims = false;
        opts.TokenValidationParameters = jwtService.ValidationParameters();
    });
builder.Services.AddAuthorization();
builder.Services.AddSingleton(jwtService);
builder.Services.AddSingleton<IAuthorizationRepository>(authorizationRepo);
builder.Services.AddGrpc();

WebApplication app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapGrpcService<PaymentsGrpcService>();

app.MapPost("/auth/login", async (LoginRequest req) =>
{
    if (string.IsNullOrWhiteSpace(req.Username) || string.IsNullOrWhiteSpace(req.Password))
        return Results.BadRequest();
    string? username = await authService.AuthenticateAsync(req.Username, req.Password);
    if (username == null)
        return Results.Unauthorized();
    
    return Results.Ok(new { token = jwtService.Issue(username) });
});

app.MapGet("/auth/me", (ClaimsPrincipal user) =>
    Results.Ok(new { username = user.FindFirstValue(JwtRegisteredClaimNames.Sub) })
).RequireAuthorization();

using CancellationTokenSource shutdown = new CancellationTokenSource();
app.Lifetime.ApplicationStopping.Register(() => shutdown.Cancel());

TcpServer tcpServer = new TcpServer();
Task tcpTask = RunTcpAsync(tcpServer, shutdown.Token, app);

_ = Task.Run(async () =>
{
    Console.WriteLine("Escriba 'salir' para cerrar el servidor.");
    while (!shutdown.IsCancellationRequested)
    {
        string? input = Console.ReadLine();
        string command = Regex.Replace(input ?? "", @"\x1B?\[[0-9;?]*[A-Za-z]", "").Trim();
        if (string.Equals(command, "salir", StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("Cerrando conexiones activas...");
            shutdown.Cancel();
            await app.StopAsync();
            break;
        }
        if (command.Length > 0)
            Console.WriteLine($"Comando no reconocido: '{command}'. Escriba 'salir' para cerrar el servidor.");
    }
});

Console.WriteLine($"REST escuchando en http://0.0.0.0:{ServerConfig.RestPort}.");
Console.WriteLine($"gRPC escuchando en http://0.0.0.0:{ServerConfig.GrpcPort}.");
await app.RunAsync();
await tcpTask;
Console.WriteLine("Servidor cerrado.");

static async Task RunTcpAsync(TcpServer server, CancellationToken ct, WebApplication webApp)
{
    try
    {
        await server.StartAsync(ServerConfig.Port, ServerConfig.ImagesFolder, ServerConfig.LoadSampleData, ct);
    }
    catch (OperationCanceledException) { }
    catch (System.Net.Sockets.SocketException ex)
    {
        Console.Error.WriteLine($"No se pudo ejecutar el servidor TCP: {ex.Message}");
        Environment.ExitCode = 1;
        await webApp.StopAsync();
    }
}

record LoginRequest(string Username, string Password);
