namespace Edison.Payments.Persistence.Interfaces;

public interface IPaymentRepository
{
    Task<PaymentAttemptDto?> GetByRequestKeyAsync(string username, string requestKey);
    Task<PaymentAttemptDto?> GetByAttemptIdAsync(Guid attemptId);
    Task<IReadOnlyList<PaymentAttemptDto>> GetByReservationAsync(Guid reservationId, string username);
    Task<CreateAttemptResult> CreateAsync(Guid attemptId, string requestKey, Guid reservationId, string username);
    Task<ProcessAttemptResult> ProcessAsync(Guid attemptId, PaymentState finalState, int? authorizedAmount, string? denialCode, PendingActionType? pendingAction);
    Task<ChosenOutcome?> CommitChosenOutcomeAsync(Guid attemptId, ChosenOutcome outcome);
    Task<IEnumerable<PaymentAttemptDto>> GetPendingWithChosenOutcomeAsync();
    Task<IEnumerable<PendingReleaseDto>> GetPendingReleasesAsync();
    Task DeletePendingActionAsync(Guid actionId);
    Task<IEnumerable<PendingWebhookDto>> GetPendingWebhooksAsync();
    Task UpdateWebhookAttemptAsync(Guid actionId, DateTime nextAttemptAt);
    Task MarkAsSoldAndDeletePendingActionAsync(Guid attemptId, Guid actionId);
}

public enum ProcessAttemptResultCode
{
    Processed,
    AlreadyProcessed,
    AttemptNotFound
}

public record ProcessAttemptResult(ProcessAttemptResultCode Code, PaymentAttemptDto? Attempt);

public record PaymentAttemptDto(
    Guid AttemptId,
    string RequestKey,
    Guid ReservationId,
    string RequestingUsername,
    PaymentState State,
    DateTime CreatedAt,
    int? AuthorizedAmount,
    ChosenOutcome? ChosenOutcome,
    string? DenialCode,
    DateTime? ProcessedAt,
    PendingActionType? PendingAction);

public enum PaymentState
{
    Pending = 0,
    Accredited = 1,
    Rejected = 2,
    Sold = 3,
    AuthorizationDenied = 4
}

public enum PendingActionType
{
    Webhook = 0,
    Release = 1
}

public enum ChosenOutcome
{
    Accredited = 0,
    Rejected = 1
}

public enum CreateAttemptResultCode
{
    Created,
    AlreadyExists,
    ConflictingRequest
}

public record CreateAttemptResult(CreateAttemptResultCode Code, PaymentAttemptDto? Attempt);

public record PendingReleaseDto(Guid ActionId, Guid AttemptId, Guid ReservationId);

public record PendingWebhookDto(Guid ActionId, Guid AttemptId, Guid ReservationId, int Amount, DateTime SoldAt, int Attempts);
