CREATE TABLE IF NOT EXISTS PendingPaymentActions (
    Id CHAR(36) PRIMARY KEY,
    AttemptId CHAR(36) NOT NULL,
    ActionType TINYINT NOT NULL,
    CreatedAt DATETIME NOT NULL,
    UNIQUE KEY uq_pending_attempt_action (AttemptId, ActionType)
);
