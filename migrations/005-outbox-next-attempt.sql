-- Agrega la fecha del próximo intento de publicación de cada evento. Admite reejecución.
-- Los pendientes existentes quedan sin fecha y se publican en la próxima vuelta.
SET @add_next_attempt_at = IF(
    EXISTS(SELECT 1 FROM information_schema.COLUMNS
           WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Outbox' AND COLUMN_NAME = 'NextAttemptAt'),
    'SELECT 1',
    'ALTER TABLE Outbox ADD COLUMN NextAttemptAt DATETIME(6) NULL AFTER LastError');
PREPARE migration_statement FROM @add_next_attempt_at;
EXECUTE migration_statement;
DEALLOCATE PREPARE migration_statement;
