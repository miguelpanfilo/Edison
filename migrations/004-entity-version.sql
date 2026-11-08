-- Detener las aplicaciones que escriben en la base antes de ejecutar.
-- Las filas existentes quedan en versión 1. Admite reejecución.
SET @add_vehicle_version = IF(
    EXISTS(SELECT 1 FROM information_schema.COLUMNS
           WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Vehiculos' AND COLUMN_NAME = 'Version'),
    'SELECT 1',
    'ALTER TABLE Vehiculos ADD COLUMN Version BIGINT NOT NULL DEFAULT 1');
PREPARE migration_statement FROM @add_vehicle_version;
EXECUTE migration_statement;
DEALLOCATE PREPARE migration_statement;

SET @add_reservation_version = IF(
    EXISTS(SELECT 1 FROM information_schema.COLUMNS
           WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Reservas' AND COLUMN_NAME = 'Version'),
    'SELECT 1',
    'ALTER TABLE Reservas ADD COLUMN Version BIGINT NOT NULL DEFAULT 1');
PREPARE migration_statement FROM @add_reservation_version;
EXECUTE migration_statement;
DEALLOCATE PREPARE migration_statement;
