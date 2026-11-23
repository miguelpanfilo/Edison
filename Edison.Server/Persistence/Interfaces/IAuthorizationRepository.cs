namespace Edison.Server.Persistence.Interfaces;

public interface IAuthorizationRepository
{
    Task<AuthorizationResult> AuthorizeAsync(Guid attemptId, Guid reservationId, string username);
    Task<AuthorizedAttemptDto?> GetByAttemptIdAsync(Guid attemptId);
    Task<AuthorizedAttemptDto?> GetActiveAttemptByIdAsync(Guid attemptId);
    Task<ReleaseResult> ReleaseAttemptAsync(Guid attemptId, Guid reservationId);
    Task<AuthorizationResult> CheckEligibilityAsync(Guid reservationId, string username);
}

public record AuthorizedAttemptDto(
    Guid AttemptId,
    Guid ReservationId,
    string Username,
    int AuthorizedAmount,
    DateTime AuthorizedAt);

public enum AuthorizationResultCode
{
    Authorized,
    AlreadyAuthorized,
    ReservationNotFound,
    WrongOwner,
    InvalidState,
    AmountNotAvailable,
    ConflictingAttempt,
    AlreadySold,
    Eligible
}

public record AuthorizationResult(AuthorizationResultCode Code, int AuthorizedAmount = 0);

public enum ReleaseResultCode
{
    Released,
    AlreadyReleased,
    AttemptNotFound,
    WrongAttempt,
    AlreadySold
}

public record ReleaseResult(ReleaseResultCode Code);
