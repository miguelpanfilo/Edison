using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Edison.Payments.Configuration;
using Edison.Payments.Persistence;
using Edison.Payments.Persistence.Interfaces;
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

WebApplication app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();

DatabaseConnection db = new DatabaseConnection(PaymentsConfig.DbConnectionString);
IPaymentRepository paymentRepo = new PaymentRepository(db);

app.MapPost("/payments", async (PaymentRequest req, HttpContext ctx) =>
{
    string? username = ctx.User.FindFirstValue(JwtRegisteredClaimNames.Sub);
    if (username is null)
        return Results.Json(new ErrorResponse("unauthorized", "Token ausente, inválido o vencido."), statusCode: 401);

    if (req.ReservationId == Guid.Empty || string.IsNullOrWhiteSpace(req.RequestKey) || req.RequestKey.Length > 100)
        return Results.Json(new ErrorResponse("invalid_data", "Datos de entrada inválidos: reservationId requerido, requestKey requerido y de hasta 100 caracteres."), statusCode: 422);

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

Console.WriteLine($"Servidor de pagos escuchando en el puerto {PaymentsConfig.RestPort}.");
await app.RunAsync();
Console.WriteLine("Servidor de pagos cerrado.");

static object ToResponse(PaymentAttemptDto attempt) => new
{
    attemptId = attempt.AttemptId,
    reservationId = attempt.ReservationId,
    requestKey = attempt.RequestKey,
    state = attempt.State.ToString()
};

record PaymentRequest(Guid ReservationId, string RequestKey);
record ErrorResponse(string Code, string Message);
