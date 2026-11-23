-- Crea la tabla de eventos pendientes de publicar. Admite reejecución: no modifica una tabla existente.
CREATE TABLE IF NOT EXISTS Outbox (
    Id BIGINT AUTO_INCREMENT PRIMARY KEY,
    EventId CHAR(36) NOT NULL UNIQUE,
    Exchange VARCHAR(100) NOT NULL,
    EventType VARCHAR(100) NOT NULL,
    Payload LONGTEXT NOT NULL,
    State TINYINT NOT NULL DEFAULT 0,
    CreatedAt DATETIME(6) NOT NULL,
    SentAt DATETIME(6) NULL,
    Attempts INT NOT NULL DEFAULT 0,
    LastError VARCHAR(500) NULL,
    INDEX IX_Outbox_Pendientes (State, Id)
);
