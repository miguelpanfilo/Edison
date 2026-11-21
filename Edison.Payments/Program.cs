using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Edison.Payments.Configuration;
using Edison.Payments.Grpc;
using Edison.Payments.Persistence;
using Edison.Payments.Persistence.Interfaces;
using Edison.Payments.Processing;
using Edison.Payments.Recovery;
using Grpc.Core;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

WebApplicationBuilder builder = WebApplication.CreateBuilder();
builder.WebHost.UseUrls($"http://0.0.0.0:{PaymentsConfig.RestPort}");

SymmetricSecurityKey jwtKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(PaymentsConfig.JwtSigningKey));
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = jwtKey,
            ValidateIssuer = true,
            ValidIssuer = PaymentsConfig.JwtIssuer,
            ValidateAudience = true,
            ValidAudience = PaymentsConfig.JwtAudience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
        options.Events = new JwtBearerEvents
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

builder.Services.AddSingleton(new DatabaseConnection(PaymentsConfig.DbConnectionString));
builder.Services.AddSingleton<IPaymentRepository, PaymentRepository>();
builder.Services.AddSingleton(new PaymentsGrpcClient(PaymentsConfig.PrincipalGrpcUrl, PaymentsConfig.InternalApiKey));
builder.Services.AddSingleton<PaymentProcessor>();
builder.Services.AddHostedService<PendingAttemptsRecoveryService>();
builder.Services.AddHostedService<PendingReleasesService>();
builder.Services.AddHostedService<WebhookNotificationService>();

WebApplication app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();

IPaymentRepository paymentRepo = app.Services.GetRequiredService<IPaymentRepository>();
PaymentProcessor paymentProcessor = app.Services.GetRequiredService<PaymentProcessor>();
PaymentsGrpcClient principalClient = app.Services.GetRequiredService<PaymentsGrpcClient>();

app.MapPost("/payments", async (PaymentRequest req, HttpContext ctx) =>
{
    string? username = ctx.User.FindFirstValue(JwtRegisteredClaimNames.Sub);
    if (username is null)
        return Results.Json(new ErrorResponse("unauthorized", "Token ausente, inválido o vencido."), statusCode: 401);

    if (req.ReservationId == Guid.Empty || string.IsNullOrWhiteSpace(req.RequestKey) || req.RequestKey.Length > 100)
        return Results.Json(new ErrorResponse("invalid_data", "Datos de entrada inválidos: reservationId requerido, requestKey requerido y de hasta 100 caracteres."), statusCode: 422);

    PaymentAttemptDto? existing = await paymentRepo.GetByRequestKeyAsync(username, req.RequestKey);
    if (existing is not null)
        return existing.ReservationId == req.ReservationId
            ? Results.Ok(ToResponse(existing))
            : Results.Json(new ErrorResponse("conflict", "Ya existe una solicitud diferente para esta clave."), statusCode: 409);

    EligibilityResult eligibility;
    try
    {
        eligibility = await principalClient.CheckEligibilityAsync(req.ReservationId, username);
    }
    catch (RpcException ex)
    {
        Console.Error.WriteLine($"Error al llamar al principal por gRPC: {ex.StatusCode} - {ex.Status.Detail}");
        return ex.StatusCode is StatusCode.Unavailable or StatusCode.DeadlineExceeded
            ? Results.Json(new ErrorResponse("temporary_failure", "Error temporal al contactar al principal, reintente más tarde."), statusCode: 503)
            : Results.Json(new ErrorResponse("internal_error", "No se pudo registrar el pago por un error interno."), statusCode: 500);
    }

    if (!eligibility.Eligible)
        return eligibility.Code == "ReservationNotFound"
            ? Results.Json(new ErrorResponse("not_found", eligibility.Message), statusCode: 404)
            : Results.Json(new ErrorResponse("not_eligible", eligibility.Message), statusCode: 409);

    Guid attemptId = Guid.NewGuid();
    CreateAttemptResult result = await paymentRepo.CreateAsync(attemptId, req.RequestKey, req.ReservationId, username);

    return result.Code switch
    {
        CreateAttemptResultCode.Created => Results.Created(
            $"/payments/{result.Attempt!.AttemptId}",
            ToResponse(result.Attempt)),
        CreateAttemptResultCode.AlreadyExists => Results.Ok(ToResponse(result.Attempt!)),
        _ => Results.Json(
            new ErrorResponse("conflict", "Ya existe una solicitud diferente para esta clave."), statusCode: 409)
    };
}).RequireAuthorization();

app.MapGet("/payments/{attemptId:guid}", async (Guid attemptId, HttpContext ctx) =>
{
    string? username = ctx.User.FindFirstValue(JwtRegisteredClaimNames.Sub);
    if (username is null)
        return Results.Json(new ErrorResponse("unauthorized", "Token ausente, inválido o vencido."), statusCode: 401);

    PaymentAttemptDto? attempt = await paymentRepo.GetByAttemptIdAsync(attemptId);
    if (attempt is null || !string.Equals(attempt.RequestingUsername, username, StringComparison.OrdinalIgnoreCase))
        return Results.Json(new ErrorResponse("not_found", "Intento no encontrado."), statusCode: 404);

    return Results.Ok(ToResponse(attempt));
}).RequireAuthorization();

app.MapGet("/reservations/{reservationId:guid}/payments", async (Guid reservationId, HttpContext ctx) =>
{
    string? username = ctx.User.FindFirstValue(JwtRegisteredClaimNames.Sub);
    if (username is null)
        return Results.Json(new ErrorResponse("unauthorized", "Token ausente, inválido o vencido."), statusCode: 401);

    IReadOnlyList<PaymentAttemptDto> attempts = await paymentRepo.GetByReservationAsync(reservationId, username);
    return Results.Ok(attempts.Select(ToResponse));
}).RequireAuthorization();

app.MapPost("/payments/{attemptId:guid}/process", async (Guid attemptId, ProcessRequest req, HttpContext ctx) =>
{
    string? username = ctx.User.FindFirstValue(JwtRegisteredClaimNames.Sub);
    if (username is null)
        return Results.Json(new ErrorResponse("unauthorized", "Token ausente, inválido o vencido."), statusCode: 401);

    if (!string.Equals(req.Outcome, "accredited", StringComparison.OrdinalIgnoreCase) &&
        !string.Equals(req.Outcome, "rejected", StringComparison.OrdinalIgnoreCase))
        return Results.Json(new ErrorResponse("invalid_data", "outcome debe ser 'accredited' o 'rejected'."), statusCode: 422);

    PaymentAttemptDto? attempt = await paymentRepo.GetByAttemptIdAsync(attemptId);
    if (attempt is null || !string.Equals(attempt.RequestingUsername, username, StringComparison.OrdinalIgnoreCase))
        return Results.Json(new ErrorResponse("not_found", "Intento no encontrado."), statusCode: 404);

    if (attempt.State != PaymentState.Pending)
        return Results.Ok(ToResponse(attempt));

    ChosenOutcome requestedOutcome = string.Equals(req.Outcome, "rejected", StringComparison.OrdinalIgnoreCase)
        ? ChosenOutcome.Rejected
        : ChosenOutcome.Accredited;

    ChosenOutcome? committed = await paymentRepo.CommitChosenOutcomeAsync(attemptId, requestedOutcome);
    if (committed is null)
    {
        PaymentAttemptDto? current = await paymentRepo.GetByAttemptIdAsync(attemptId);
        return current is null
            ? Results.Json(new ErrorResponse("not_found", "Intento no encontrado."), statusCode: 404)
            : Results.Ok(ToResponse(current));
    }

    ProcessAttemptResult result;
    try
    {
        result = await paymentProcessor.AuthorizeAndProcessAsync(attempt, committed.Value);
    }
    catch (RpcException ex)
    {
        Console.Error.WriteLine($"Error al llamar al principal por gRPC: {ex.StatusCode} - {ex.Status.Detail}");
        return ex.StatusCode is StatusCode.Unavailable or StatusCode.DeadlineExceeded
            ? Results.Json(new ErrorResponse("temporary_failure", "Error temporal al contactar al principal, reintente más tarde."), statusCode: 503)
            : Results.Json(new ErrorResponse("internal_error", "No se pudo procesar el pago por un error interno."), statusCode: 500);
    }

    return result.Code == ProcessAttemptResultCode.AttemptNotFound
        ? Results.Json(new ErrorResponse("not_found", "Intento no encontrado."), statusCode: 404)
        : Results.Ok(ToResponse(result.Attempt!));
}).RequireAuthorization();

Console.WriteLine($"Servidor de pagos escuchando en el puerto {PaymentsConfig.RestPort}.");
await app.RunAsync();
Console.WriteLine("Servidor de pagos cerrado.");

static object ToResponse(PaymentAttemptDto attempt) => new
{
    attemptId = attempt.AttemptId,
    reservationId = attempt.ReservationId,
    requestKey = attempt.RequestKey,
    state = attempt.State.ToString(),
    processing = attempt.State != PaymentState.Pending ? "Completed"
        : attempt.ChosenOutcome is null ? "NotRequested"
        : "InProgress",
    authorizedAmount = attempt.AuthorizedAmount,
    denialCode = attempt.DenialCode,
    notification = attempt.State switch
    {
        PaymentState.Sold => "Delivered",
        PaymentState.Accredited => attempt.PendingAction == PendingActionType.Webhook ? "Pending" : "Failed",
        _ => null
    },
    release = attempt.State == PaymentState.Rejected
        ? (attempt.PendingAction == PendingActionType.Release ? "Pending" : "Completed")
        : null,
    createdAt = attempt.CreatedAt.ToString("s"),
    processedAt = attempt.ProcessedAt?.ToString("s")
};

record PaymentRequest(Guid ReservationId, string RequestKey);
record ProcessRequest(string Outcome);
record ErrorResponse(string Code, string Message);
