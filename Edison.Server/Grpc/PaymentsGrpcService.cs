using Edison.Server.Configuration;
using Edison.Server.Persistence.Interfaces;
using Grpc.Core;

namespace Edison.Server.Grpc;

public class PaymentsGrpcService : Payments.PaymentsBase
{
    private readonly IAuthorizationRepository _authorizations;

    public PaymentsGrpcService(IAuthorizationRepository authorizations)
    {
        _authorizations = authorizations;
    }

    public override async Task<InitiatePaymentResponse> InitiatePayment(
        InitiatePaymentRequest request, ServerCallContext context)
    {
        ValidateInternalKey(context);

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

    private static void ValidateInternalKey(ServerCallContext context)
    {
        string? key = context.RequestHeaders
            .FirstOrDefault(h => h.Key == "x-internal-key")?.Value;
        if (!string.Equals(key, ServerConfig.InternalApiKey, StringComparison.Ordinal))
            throw new RpcException(new Status(StatusCode.Unauthenticated, "Clave interna inválida."));
    }
}
