-- Detener el servidor antes de ejecutar sobre la base existente.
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
