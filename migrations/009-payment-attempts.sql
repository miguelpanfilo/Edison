CREATE TABLE IF NOT EXISTS PaymentAttempts (
    AttemptId CHAR(36) PRIMARY KEY,
    RequestKey VARCHAR(100) NOT NULL,
    ReservationId CHAR(36) NOT NULL,
    RequestingUsername VARCHAR(100) NOT NULL,
    State TINYINT NOT NULL DEFAULT 0,
    CreatedAt DATETIME NOT NULL,
    AuthorizedAmount INT NULL,
    UNIQUE KEY uq_payment_request_key (RequestingUsername, RequestKey)
);
