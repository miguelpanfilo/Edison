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
    CreatorUsername VARCHAR(100) NOT NULL
);

CREATE TABLE IF NOT EXISTS Reservas (
    Id CHAR(36) PRIMARY KEY,
    VehicleModelName VARCHAR(100) NOT NULL,
    RequestingUsername VARCHAR(100) NOT NULL,
    CreationDate DATETIME NOT NULL,
    State INT NOT NULL,
    LastUpdateDate DATETIME NOT NULL
);

CREATE TABLE IF NOT EXISTS Historial (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    Username VARCHAR(100) NOT NULL,
    ActivityType VARCHAR(100) NOT NULL,
    Timestamp DATETIME NOT NULL,
    Detail VARCHAR(500) NOT NULL
);
