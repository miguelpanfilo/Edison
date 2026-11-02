-- Detener el servidor antes de ejecutar sobre la base existente.
-- Las reservas previas conservan NULL: su precio historico no es recuperable.
SET @add_reserved_price = IF(
    EXISTS(SELECT 1 FROM information_schema.COLUMNS
           WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Reservas' AND COLUMN_NAME = 'ReservedPrice'),
    'SELECT 1',
    'ALTER TABLE Reservas ADD COLUMN ReservedPrice INT NULL');
PREPARE migration_statement FROM @add_reserved_price;
EXECUTE migration_statement;
DEALLOCATE PREPARE migration_statement;

DELIMITER $$
DROP TRIGGER IF EXISTS trg_reserva_insert$$

CREATE TRIGGER trg_reserva_insert
BEFORE INSERT ON Reservas
FOR EACH ROW
BEGIN
    DECLARE currentPrice INT;

    UPDATE Vehiculos
    SET ReservedUnits = ReservedUnits + 1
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


DELIMITER ;

