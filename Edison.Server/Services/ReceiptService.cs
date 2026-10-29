using Edison.Common.Models;

namespace Edison.Server.Services;

public class ReceiptService
{
    private readonly string _folder;

    public ReceiptService(string folder)
    {
        _folder = folder;
    }

    public Task GenerateAsync(ReservationDto reservation)
    {
        Directory.CreateDirectory(_folder);
        string path = Path.Combine(_folder, $"comprobante-{reservation.Id}.txt");
        string content = $"Reserva: {reservation.Id}{Environment.NewLine}" +
                         $"Usuario: {reservation.RequestingUsername}{Environment.NewLine}" +
                         $"Modelo: {reservation.VehicleModelName}{Environment.NewLine}" +
                         $"Fecha de confirmación: {reservation.LastUpdateDate:O}{Environment.NewLine}";
        return File.WriteAllTextAsync(path, content);
    }
}
