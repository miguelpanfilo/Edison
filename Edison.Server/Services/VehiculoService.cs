using Edison.Common.Models;
using Edison.Common.Protocol;
using Edison.Server.Persistence.Interfaces;
using Edison.Server.Services.Interfaces;

namespace Edison.Server.Services;

public class VehiculoService : IVehiculoService
{
    private readonly IVehiculoRepository _vehicleRepository;

    public VehiculoService(IVehiculoRepository vehicleRepository)
    {
        _vehicleRepository = vehicleRepository;
    }

    public StatusCode Add(VehiculoDto vehicle, string creatorUsername)
    {
        if (string.IsNullOrWhiteSpace(vehicle.NombreModelo) || vehicle.Precio <= 0 || vehicle.Stock < 0)
            return StatusCode.InvalidData;

        vehicle.UsuarioCreador = creatorUsername;
        vehicle.UnidadesReservadas = 0;
        vehicle.RutaImagen = null;

        return _vehicleRepository.TryAdd(vehicle)
            ? StatusCode.Ok
            : StatusCode.VehicleAlreadyExists;
    }

    public StatusCode CanUploadImage(string modelName, string username)
    {
        VehiculoDto? vehicle = _vehicleRepository.GetByName(modelName);
        if (vehicle == null)
            return StatusCode.NotFound;

        if (vehicle.UsuarioCreador != username)
            return StatusCode.OperationNotAllowed;

        return StatusCode.Ok;
    }

    public StatusCode SetImage(string modelName, string imagePath, out string? previousImagePath)
    {
        string? previous = null;
        bool updated = _vehicleRepository.TryUpdate(modelName, v =>
        {
            previous = v.RutaImagen;
            v.RutaImagen = imagePath;
        });

        previousImagePath = previous;
        return updated ? StatusCode.Ok : StatusCode.NotFound;
    }

    public StatusCode Modificar(string modelName, VehiculoDto datosNuevos, string usuarioSolicitante)
    {
        VehiculoDto? vehicle = _vehicleRepository.GetByName(modelName);
        if (vehicle == null)
            return StatusCode.NotFound;

        if (vehicle.UsuarioCreador != usuarioSolicitante)
            return StatusCode.OperationNotAllowed;

        if (datosNuevos.Stock < vehicle.UnidadesReservadas)
            return StatusCode.InvalidData;

        _vehicleRepository.TryUpdate(modelName, v =>
        {
            v.Descripcion = datosNuevos.Descripcion;
            v.Precio = datosNuevos.Precio;
            v.FechaEntregaPrometida = datosNuevos.FechaEntregaPrometida;
            v.Stock = datosNuevos.Stock;
        });

        return StatusCode.Ok;
    }
}
