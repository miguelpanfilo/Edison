using Edison.Server.Persistence.Interfaces;
using Edison.Server.Services;
using Grpc.Core;
using System.IdentityModel.Tokens.Jwt;

namespace Edison.Server.Grpc;

public class PaymentsGrpcService : Payments.PaymentsBase
{
    private readonly IAuthorizationRepository _authorizations;
    private readonly JwtService _jwtService;

    public PaymentsGrpcService(IAuthorizationRepository authorizations, JwtService jwtService)
    {
        _authorizations = authorizations;
        _jwtService = jwtService;
    }

    public override async Task<InitiatePaymentResponse> InitiatePayment(
        InitiatePaymentRequest request, ServerCallContext context)
    {
        ValidateToken(context);

        if (!Guid.TryParse(request.ReservationId, out Guid reservationId) ||
            !Guid.TryParse(request.AttemptId, out Guid attemptId) ||
            string.IsNullOrWhiteSpace(request.Username))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Datos de entrada inválidos."));

        AuthorizationResult result = await _authorizations.AuthorizeAsync(attemptId, reservationId, request.Username);

        return result.Code switch
        {
            AuthorizationResultCode.Authorized => new InitiatePaymentResponse
            {
                Authorized = true, Code = "Authorized",
                Amount = result.AuthorizedAmount, Message = "Pago autorizado."
            },
            AuthorizationResultCode.AlreadyAuthorized => new InitiatePaymentResponse
            {
                Authorized = true, Code = "Authorized",
                Amount = result.AuthorizedAmount, Message = "Intento ya autorizado previamente."
            },
            AuthorizationResultCode.ReservationNotFound or AuthorizationResultCode.WrongOwner =>
                new InitiatePaymentResponse
                {
                    Authorized = false, Code = "ReservationNotFound",
                    Message = "Reserva no encontrada."
                },
            AuthorizationResultCode.InvalidState =>
                new InitiatePaymentResponse
                {
                    Authorized = false, Code = "InvalidState",
                    Message = "La reserva no está confirmada."
                },
            AuthorizationResultCode.AmountNotAvailable =>
                new InitiatePaymentResponse
                {
                    Authorized = false, Code = "AmountNotAvailable",
                    Message = "La reserva no tiene importe reservado."
                },
            AuthorizationResultCode.ConflictingAttempt =>
                new InitiatePaymentResponse
                {
                    Authorized = false, Code = "ConflictingAttempt",
                    Message = "Ya existe un intento activo para esta reserva."
                },
            AuthorizationResultCode.AlreadySold =>
                new InitiatePaymentResponse
                {
                    Authorized = false, Code = "AlreadySold",
                    Message = "La reserva ya fue vendida."
                },
            _ => throw new RpcException(new Status(StatusCode.Internal, "Error interno."))
        };
    }

    private void ValidateToken(ServerCallContext context)
    {
        string? authHeader = context.RequestHeaders
            .FirstOrDefault(h => h.Key == "authorization")?.Value;
        if (authHeader is null || !authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            throw new RpcException(new Status(StatusCode.Unauthenticated, "Token ausente."));

        string token = authHeader["Bearer ".Length..];
        try
        {
            new JwtSecurityTokenHandler().ValidateToken(token, _jwtService.ValidationParameters(), out _);
        }
        catch
        {
            throw new RpcException(new Status(StatusCode.Unauthenticated, "Token inválido o vencido."));
        }
    }
}
