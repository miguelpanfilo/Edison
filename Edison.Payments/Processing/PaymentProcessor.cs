using Edison.Payments.Grpc;
using Edison.Payments.Persistence.Interfaces;

namespace Edison.Payments.Processing;

public class PaymentProcessor
{
    private readonly IPaymentRepository _repository;
    private readonly PaymentsGrpcClient _grpcClient;

    public PaymentProcessor(IPaymentRepository repository, PaymentsGrpcClient grpcClient)
    {
        _repository = repository;
        _grpcClient = grpcClient;
    }

    public async Task<ProcessAttemptResult> AuthorizeAndProcessAsync(
        PaymentAttemptDto attempt, ChosenOutcome outcome, CancellationToken cancellationToken = default)
    {
        InitiatePaymentResult grpcResult = await _grpcClient.InitiatePaymentAsync(
            attempt.AttemptId, attempt.ReservationId, attempt.RequestingUsername, cancellationToken);

        if (!grpcResult.Authorized)
            return await _repository.ProcessAsync(
                attempt.AttemptId, PaymentState.AuthorizationDenied, null, grpcResult.Code, null);

        return outcome == ChosenOutcome.Rejected
            ? await _repository.ProcessAsync(
                attempt.AttemptId, PaymentState.Rejected, grpcResult.Amount, null, PendingActionType.Release)
            : await _repository.ProcessAsync(
                attempt.AttemptId, PaymentState.Accredited, grpcResult.Amount, null, PendingActionType.Webhook);
    }
}
