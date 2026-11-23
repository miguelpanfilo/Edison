-- Detener el servidor antes de ejecutar sobre la base existente.
-- Ejecutar con root: el usuario de la aplicación no tiene permiso para crear triggers.
-- Si falla a mitad de camino, volver a ejecutar el archivo completo; admite reejecución.
-- Los triggers de reservas pasan a incrementar Vehiculos.Version junto con ReservedUnits.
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
