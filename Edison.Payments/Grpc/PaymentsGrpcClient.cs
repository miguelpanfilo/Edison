using Edison.Payments.Configuration;
using Edison.Server.Grpc;
using Grpc.Core;
using Grpc.Net.Client;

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
        Payments.PaymentsClient client = new Payments.PaymentsClient(channel);
        Metadata headers = new Metadata { { "x-internal-key", _internalKey } };

        InitiatePaymentResponse response = await client.InitiatePaymentAsync(
            new InitiatePaymentRequest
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
        Payments.PaymentsClient client = new Payments.PaymentsClient(channel);
        Metadata headers = new Metadata { { "x-internal-key", _internalKey } };

        ReleaseAttemptResponse response = await client.ReleaseAttemptAsync(
            new ReleaseAttemptRequest
            {
                AttemptId = attemptId.ToString(),
                ReservationId = reservationId.ToString()
            },
            headers: headers,
            deadline: DateTime.UtcNow.Add(CallTimeout),
            cancellationToken: cancellationToken);

        return new ReleaseAttemptResult(response.Released, response.Code, response.Message);
    }
}

public record InitiatePaymentResult(bool Authorized, string Code, int Amount, string Message);
public record ReleaseAttemptResult(bool Released, string Code, string Message);
