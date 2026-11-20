namespace Edison.PaymentsClient.Api;

public record LoginResponse(string Token);

public record CatalogItem(string ModelName, int Price, int AvailableUnits, long Version);

public record MyReservation(Guid Id, string VehicleModelName, string State, int? ReservedPrice, string PaymentCondition);

public record PaymentAttempt(
    Guid AttemptId,
    Guid ReservationId,
    string RequestKey,
    string State,
    string Processing,
    int? AuthorizedAmount,
    string? DenialCode,
    string? Notification,
    string? Release,
    string CreatedAt,
    string? ProcessedAt);

public record ErrorBody(string? Code, string? Message);
