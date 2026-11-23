CREATE TABLE IF NOT EXISTS Usuarios (
    Username VARCHAR(100) PRIMARY KEY,
    Password VARCHAR(255) NOT NULL
);

CREATE TABLE IF NOT EXISTS Vehiculos (
    ModelName VARCHAR(100) PRIMARY KEY,
    Description TEXT NOT NULL,
    Price INT NOT NULL,
    PromisedDeliveryDate DATETIME NOT NULL,
    Stock INT NOT NULL,
    ReservedUnits INT NOT NULL DEFAULT 0,
    ImagePath VARCHAR(500) NULL,
    CreatorUsername VARCHAR(100) NOT NULL,
    IsActive BOOLEAN NOT NULL DEFAULT TRUE,
    Version BIGINT NOT NULL DEFAULT 1
);

CREATE TABLE IF NOT EXISTS Reservas (
    Id CHAR(36) PRIMARY KEY,
    VehicleModelName VARCHAR(100) NOT NULL,
    RequestingUsername VARCHAR(100) NOT NULL,
    CreationDate DATETIME NOT NULL,
    State INT NOT NULL,
    LastUpdateDate DATETIME NOT NULL,
    ReservedPrice INT NULL,
    Version BIGINT NOT NULL DEFAULT 1
);

CREATE TABLE IF NOT EXISTS Ventas (
    Id CHAR(36) PRIMARY KEY,
    PaymentId CHAR(36) NOT NULL,
    ReservationId CHAR(36) NOT NULL,
    VehicleModelName VARCHAR(100) NOT NULL,
    VehicleDescription TEXT NOT NULL,
    BuyerUsername VARCHAR(100) NOT NULL,
    Amount INT NOT NULL,
    SoldAt DATETIME NOT NULL,
    UNIQUE KEY uq_ventas_reservation (ReservationId),
    UNIQUE KEY uq_ventas_payment (PaymentId)
);

CREATE TABLE IF NOT EXISTS AuthorizedAttempts (
    AttemptId CHAR(36) PRIMARY KEY,
    ReservationId CHAR(36) NOT NULL,
    RequestingUsername VARCHAR(100) NOT NULL,
    AuthorizedAmount INT NOT NULL,
    AuthorizedAt DATETIME NOT NULL
);

CREATE TABLE IF NOT EXISTS ActiveAttempts (
    ReservationId CHAR(36) PRIMARY KEY,
    AttemptId CHAR(36) NOT NULL
);

CREATE TABLE IF NOT EXISTS PaymentAttempts (
    AttemptId CHAR(36) PRIMARY KEY,
    RequestKey VARCHAR(100) NOT NULL,
    ReservationId CHAR(36) NOT NULL,
    RequestingUsername VARCHAR(100) NOT NULL,
    State TINYINT NOT NULL DEFAULT 0,
    CreatedAt DATETIME NOT NULL,
    AuthorizedAmount INT NULL,
    ChosenOutcome TINYINT NULL,
    DenialCode VARCHAR(50) NULL,
    ProcessedAt DATETIME NULL,
    UNIQUE KEY uq_payment_request_key (RequestingUsername, RequestKey)
);

CREATE TABLE IF NOT EXISTS PendingPaymentActions (
    Id CHAR(36) PRIMARY KEY,
    AttemptId CHAR(36) NOT NULL,
    ActionType TINYINT NOT NULL,
    CreatedAt DATETIME NOT NULL,
    Attempts INT NOT NULL DEFAULT 0,
    NextAttemptAt DATETIME NULL,
    UNIQUE KEY uq_pending_attempt_action (AttemptId, ActionType)
);

CREATE TABLE IF NOT EXISTS Historial (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    Username VARCHAR(100) NOT NULL,
    ActivityType VARCHAR(100) NOT NULL,
    Timestamp DATETIME NOT NULL,
    Detail VARCHAR(500) NOT NULL
);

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
    NextAttemptAt DATETIME(6) NULL,
    INDEX IX_Outbox_Pendientes (State, Id)
);

DELIMITER $$

DROP TRIGGER IF EXISTS trg_reserva_insert$$

CREATE TRIGGER trg_reserva_insert
BEFORE INSERT ON Reservas
FOR EACH ROW
BEGIN
    DECLARE currentPrice INT;

    UPDATE Vehiculos
    SET ReservedUnits = ReservedUnits + 1, Version = Version + 1
    WHERE ModelName = NEW.VehicleModelName
      AND Stock - ReservedUnits > 0;

    IF ROW_COUNT() = 0 THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'NoStock', MYSQL_ERRNO = 45001;
    END IF;

    SELECT Price INTO currentPrice
    FROM Vehiculos WHERE ModelName = NEW.VehicleModelName FOR UPDATE;
    SET NEW.ReservedPrice = currentPrice;
END$$

DROP TRIGGER IF EXISTS trg_reserva_update$$

DROP TRIGGER IF EXISTS trg_reserva_active$$

CREATE TRIGGER trg_reserva_active
BEFORE INSERT ON Reservas
FOR EACH ROW PRECEDES trg_reserva_insert
BEGIN
    DECLARE activeModel BOOLEAN DEFAULT FALSE;

    SELECT IsActive INTO activeModel
    FROM Vehiculos WHERE ModelName = NEW.VehicleModelName FOR UPDATE;

    IF NOT activeModel THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'VehicleNotActive', MYSQL_ERRNO = 45002;
    END IF;
END$$

CREATE TRIGGER trg_reserva_update
AFTER UPDATE ON Reservas
FOR EACH ROW
BEGIN
    IF NEW.State IN (2, 3) AND OLD.State IN (0, 1) THEN
        UPDATE Vehiculos
        SET ReservedUnits = ReservedUnits - 1, Version = Version + 1
        WHERE ModelName = NEW.VehicleModelName
          AND ReservedUnits > 0;
    END IF;
END$$

DELIMITER ;
