using Edison.Payments.Configuration;
using Grpc.Core;
using Grpc.Net.Client;
using PrincipalGrpc = Edison.Server.Grpc;

namespace Edison.Payments.Grpc;

public class PaymentsGrpcClient
{
    private static readonly TimeSpan CallTimeout = TimeSpan.FromSeconds(30);

    private readonly string _url;
    private readonly string _internalKey;

    public PaymentsGrpcClient(string url, string internalKey)
    {
        _url = url;
        _internalKey = internalKey;
    }

    public async Task<InitiatePaymentResult> InitiatePaymentAsync(
        Guid attemptId, Guid reservationId, string username, CancellationToken cancellationToken = default)
    {
        using GrpcChannel channel = GrpcChannel.ForAddress(_url);
        PrincipalGrpc.Payments.PaymentsClient client = new PrincipalGrpc.Payments.PaymentsClient(channel);
        Metadata headers = new Metadata { { "x-internal-key", _internalKey } };

        PrincipalGrpc.InitiatePaymentResponse response = await client.InitiatePaymentAsync(
            new PrincipalGrpc.InitiatePaymentRequest
            {
                AttemptId = attemptId.ToString(),
                ReservationId = reservationId.ToString(),
                Username = username
            },
            headers: headers,
            deadline: DateTime.UtcNow.Add(CallTimeout),
            cancellationToken: cancellationToken);

        return new InitiatePaymentResult(response.Authorized, response.Code, response.Amount, response.Message);
    }

    public async Task<ReleaseAttemptResult> ReleaseAttemptAsync(
        Guid attemptId, Guid reservationId, CancellationToken cancellationToken = default)
    {
        using GrpcChannel channel = GrpcChannel.ForAddress(_url);
        PrincipalGrpc.Payments.PaymentsClient client = new PrincipalGrpc.Payments.PaymentsClient(channel);
        Metadata headers = new Metadata { { "x-internal-key", _internalKey } };

        PrincipalGrpc.ReleaseAttemptResponse response = await client.ReleaseAttemptAsync(
            new PrincipalGrpc.ReleaseAttemptRequest
            {
                AttemptId = attemptId.ToString(),
                ReservationId = reservationId.ToString()
            },
            headers: headers,
            deadline: DateTime.UtcNow.Add(CallTimeout),
            cancellationToken: cancellationToken);

        return new ReleaseAttemptResult(response.Released, response.Code, response.Message);
    }

    public async Task<EligibilityResult> CheckEligibilityAsync(
        Guid reservationId, string username, CancellationToken cancellationToken = default)
    {
        using GrpcChannel channel = GrpcChannel.ForAddress(_url);
        PrincipalGrpc.Payments.PaymentsClient client = new PrincipalGrpc.Payments.PaymentsClient(channel);
        Metadata headers = new Metadata { { "x-internal-key", _internalKey } };

        PrincipalGrpc.CheckEligibilityResponse response = await client.CheckEligibilityAsync(
            new PrincipalGrpc.CheckEligibilityRequest
            {
                ReservationId = reservationId.ToString(),
                Username = username
            },
            headers: headers,
            deadline: DateTime.UtcNow.Add(CallTimeout),
            cancellationToken: cancellationToken);

        return new EligibilityResult(response.Eligible, response.Code, response.Message);
    }
}

public record InitiatePaymentResult(bool Authorized, string Code, int Amount, string Message);
public record ReleaseAttemptResult(bool Released, string Code, string Message);
public record EligibilityResult(bool Eligible, string Code, string Message);
