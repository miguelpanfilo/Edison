namespace Edison.Server.Persistence.Interfaces;

public interface IAuthorizationRepository
{
    Task<AuthorizationResult> AuthorizeAsync(Guid attemptId, Guid reservationId, string username);
    Task<AuthorizedAttemptDto?> GetByAttemptIdAsync(Guid attemptId);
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
    AlreadySold
}

public record AuthorizationResult(AuthorizationResultCode Code, int AuthorizedAmount = 0);
