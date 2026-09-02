namespace Edison.Common.Protocol;

public enum CommandCode
{
    RegisterUser       = 1,
    Login              = 2,
    Logout             = 3,
    AddVehicle         = 10,
    UpdateVehicle      = 11,
    DeleteVehicle      = 12,
    GetVehicle         = 13,
    ListVehicles       = 14,
    UploadImage        = 15,
    DownloadImage      = 16,
    RequestReservation = 20,
    CancelReservation  = 21,
    GetReservations    = 22,
    GetHistory         = 30
}
