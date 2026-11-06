namespace Edison.Common.Protocol;

public enum StatusCode
{
    Ok                   = 0,
    InvalidCredentials   = 1,
    UserAlreadyExists    = 2,
    NotAuthenticated     = 3,
    NotFound             = 4,
    NoStock              = 5,
    OperationNotAllowed  = 6,
    InvalidData          = 7,
    VehicleAlreadyExists = 8,
    Conflict             = 9,
    InternalError        = 99
}
