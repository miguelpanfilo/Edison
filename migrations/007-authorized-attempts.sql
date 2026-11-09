-- Detener el servidor antes de ejecutar sobre la base existente.
CREATE TABLE IF NOT EXISTS AuthorizedAttempts (
    AttemptId CHAR(36) PRIMARY KEY,
    ReservationId CHAR(36) NOT NULL,
    RequestingUsername VARCHAR(100) NOT NULL,
    AuthorizedAmount INT NOT NULL,
    AuthorizedAt DATETIME NOT NULL,
    UNIQUE KEY uq_reservation_attempt (ReservationId)
);
