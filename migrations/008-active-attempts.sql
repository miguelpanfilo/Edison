-- Detener el servidor antes de ejecutar sobre la base existente.
-- Requiere haber aplicado 007-authorized-attempts.sql.
ALTER TABLE AuthorizedAttempts DROP INDEX uq_reservation_attempt;

CREATE TABLE IF NOT EXISTS ActiveAttempts (
    ReservationId CHAR(36) PRIMARY KEY,
    AttemptId CHAR(36) NOT NULL
);
