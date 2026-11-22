using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.RegularExpressions;
using Edison.Common.Models;
using Edison.Server.Configuration;
using Edison.Server.Events;
using Edison.Server.Grpc;
using Edison.Server.Network;
using Edison.Server.Persistence;
using Edison.Server.Persistence.Interfaces;
using Edison.Server.Services;
using Edison.Server.Services.Interfaces;
using Edison.Server.Storage;
using Edison.Server.Storage.Interfaces;
using Edison.Server.WebSockets;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using MySqlConnector;

Console.WriteLine("Verificando conexión a base de datos...");
try
{
    DatabaseConnection dbCheck = new DatabaseConnection(ServerConfig.DbConnectionString);
    await using MySqlConnection conn = await dbCheck.OpenAsync();
    await using MySqlCommand cmd = new MySqlCommand("SELECT 1", conn);
    await cmd.ExecuteScalarAsync();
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
ISnapshotRepository snapshotRepo = new SnapshotRepository(grpcDb);
IAuthorizationRepository authorizationRepo = new AuthorizationRepository(grpcDb);

IOutboxRepository outboxRepo = new OutboxRepository(restDb);
IVehicleRepository vehicleRepo = new VehicleRepository(restDb, outboxRepo);
IImageStorage imageStorage = new ImageStorage(ServerConfig.ImagesFolder);
CatalogChangeNotifier catalogNotifier = new CatalogChangeNotifier(vehicleRepo);
IVehicleService vehicleService = new VehicleService(vehicleRepo, imageStorage, catalogNotifier);
CatalogSocketHub catalogHub = new CatalogSocketHub(vehicleRepo, catalogNotifier);

IReservationRepository reservationRepo = new ReservationRepository(restDb, outboxRepo);
ReceiptService receiptService = new ReceiptService(ServerConfig.ReceiptsFolder);
IReservationService reservationService = new ReservationService(vehicleRepo, reservationRepo, ServerConfig.ReservationConfirmationSeconds, receiptService, catalogNotifier);

ISaleService saleService = new SaleService(new SaleRepository(restDb, outboxRepo));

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
        opts.Events = new Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerEvents
        {
            OnChallenge = async ctx =>
            {
                ctx.HandleResponse();
                ctx.Response.StatusCode = 401;
                ctx.Response.ContentType = "application/json";
                await ctx.Response.WriteAsJsonAsync(new ErrorResponse("unauthorized", "Token ausente, inválido o vencido."));
            }
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddSingleton<ISnapshotRepository>(snapshotRepo);
builder.Services.AddSingleton<IAuthorizationRepository>(authorizationRepo);
builder.Services.AddGrpc();

WebApplication app = builder.Build();
app.UseWebSockets(new WebSocketOptions { KeepAliveInterval = TimeSpan.FromSeconds(30) });
app.UseAuthentication();
app.UseAuthorization();
app.MapGrpcService<SnapshotGrpcService>();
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

app.MapGet("/catalog", async () =>
{
    var vehicles = await vehicleService.FilterAsync(new Edison.Common.Models.VehicleFilter());
    var result = vehicles
        .Where(v => v.IsActive)
        .Select(v => new CatalogItemResponse(v.ModelName, v.Price, v.Stock - v.ReservedUnits, v.Version))
        .ToList();
    return Results.Ok(result);
}).RequireAuthorization();

app.MapGet("/ws/catalog", async (HttpContext context) =>
{
    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = 400;
        await context.Response.WriteAsJsonAsync(new ErrorResponse("websocket_required", "Este endpoint solo acepta conexiones WebSocket."));
        return;
    }
    using var socket = await context.WebSockets.AcceptWebSocketAsync();
    using var stopping = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted, app.Lifetime.ApplicationStopping);
    await catalogHub.HandleAsync(socket, stopping.Token);
}).RequireAuthorization();

app.MapGet("/reservations/me", async (ClaimsPrincipal user) =>
{
    string? username = user.FindFirstValue(JwtRegisteredClaimNames.Sub);
    if (string.IsNullOrWhiteSpace(username))
        return Results.Json(new ErrorResponse("unauthorized", "Token ausente, inválido o vencido."), statusCode: 401);
    var reservations = await reservationService.GetReservationsAsync(username);
    var result = reservations
        .Select(r => new MyReservationResponse(
            r.Id,
            r.VehicleModelName,
            r.State.ToString(),
            r.ReservedPrice,
            PaymentCondition(r.State, r.ReservedPrice)))
        .ToList();
    return Results.Ok(result);
}).RequireAuthorization();

app.MapPost("/webhook/acreditacion", async (AccreditationRequest req, HttpContext ctx) =>
{
    string? key = ctx.Request.Headers["x-internal-key"].FirstOrDefault();
    if (!string.Equals(key, ServerConfig.InternalApiKey, StringComparison.Ordinal))
        return Results.Json(new ErrorResponse("unauthorized", "Clave interna inválida."), statusCode: 401);

    if (req.PaymentId == Guid.Empty || req.ReservationId == Guid.Empty || req.Amount <= 0)
        return Results.Json(new ErrorResponse("invalid_data", "Datos de entrada inválidos."), statusCode: 422);

    AuthorizedAttemptDto? attempt;
    Edison.Common.Protocol.StatusCode status;
    SaleDto? sale;
    try
    {
        attempt = await authorizationRepo.GetActiveAttemptByIdAsync(req.PaymentId);
        if (attempt is null || attempt.ReservationId != req.ReservationId)
            return Results.Json(new ErrorResponse("attempt_not_found", "Intento autorizado no encontrado para esta reserva."), statusCode: 422);
        if (attempt.AuthorizedAmount != req.Amount)
            return Results.Json(new ErrorResponse("amount_mismatch", "El importe no coincide con el intento autorizado."), statusCode: 422);
        if (req.SoldAt == default || req.SoldAt > DateTime.Now || req.SoldAt < attempt.AuthorizedAt)
            return Results.Json(new ErrorResponse("invalid_data", "Fecha de venta inválida."), statusCode: 422);

        (status, sale) = await saleService.RegisterAsync(req.PaymentId, req.ReservationId, req.Amount, req.SoldAt);
    }
    catch (MySqlException)
    {
        return Results.Json(new ErrorResponse("temporary_failure", "Error temporal, reintente más tarde."), statusCode: 503);
    }
    catch (TimeoutException)
    {
        return Results.Json(new ErrorResponse("temporary_failure", "Error temporal, reintente más tarde."), statusCode: 503);
    }
    return status switch
    {
        Edison.Common.Protocol.StatusCode.Ok => Results.Ok(new { saleId = sale!.Id }),
        Edison.Common.Protocol.StatusCode.Conflict => Results.Json(
            new ErrorResponse("conflict", "La reserva ya fue vendida con un pago diferente."), statusCode: 409),
        _ => Results.Json(new ErrorResponse("unprocessable", "La reserva no puede ser vendida."), statusCode: 422)
    };
});

using CancellationTokenSource shutdown = new CancellationTokenSource();
app.Lifetime.ApplicationStopping.Register(() => shutdown.Cancel());

TcpServer tcpServer = new TcpServer(catalogNotifier);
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

static string PaymentCondition(Edison.Common.Models.ReservationState state, int? reservedPrice) => state switch
{
    Edison.Common.Models.ReservationState.Confirmed  => reservedPrice.HasValue ? "Pago pendiente" : "Sin precio reservado",
    Edison.Common.Models.ReservationState.Sold       => "Pago completado",
    Edison.Common.Models.ReservationState.Pending    => "Sin confirmar",
    _                                                => "No aplica"
};

record LoginRequest(string Username, string Password);
record ErrorResponse(string Code, string Message);
record CatalogItemResponse(string ModelName, int Price, int AvailableUnits, long Version);
record MyReservationResponse(Guid Id, string VehicleModelName, string State, int? ReservedPrice, string PaymentCondition);
record AccreditationRequest(Guid PaymentId, Guid ReservationId, int Amount, DateTime SoldAt);
