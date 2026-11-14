namespace Edison.Payments.Persistence.Interfaces;

public interface IPaymentRepository
{
    Task<PaymentAttemptDto?> GetByRequestKeyAsync(string username, string requestKey);
    Task<CreateAttemptResult> CreateAsync(Guid attemptId, string requestKey, Guid reservationId, string username);
}

public record PaymentAttemptDto(
    Guid AttemptId,
    string RequestKey,
    Guid ReservationId,
    string RequestingUsername,
    PaymentState State,
    DateTime CreatedAt,
    int? AuthorizedAmount);

public enum PaymentState
{
    Pending = 0,
    Authorized = 1,
    Rejected = 2,
    Sold = 3
}

public enum CreateAttemptResultCode
{
    Created,
    AlreadyExists,
    ConflictingRequest
}

public record CreateAttemptResult(CreateAttemptResultCode Code, PaymentAttemptDto? Attempt);
