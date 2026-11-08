-- Detener las aplicaciones que escriben en la base antes de ejecutar.
-- Los modelos existentes quedan activos; no se modifican sus referencias.
SET @add_is_active = IF(
    EXISTS(SELECT 1 FROM information_schema.COLUMNS
           WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Vehiculos' AND COLUMN_NAME = 'IsActive'),
    'SELECT 1',
    'ALTER TABLE Vehiculos ADD COLUMN IsActive BOOLEAN NOT NULL DEFAULT TRUE');
PREPARE migration_statement FROM @add_is_active;
EXECUTE migration_statement;
DEALLOCATE PREPARE migration_statement;

DELIMITER $$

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

DELIMITER ;
