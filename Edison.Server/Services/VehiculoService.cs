using Edison.Common.Models;
using Edison.Common.Protocol;
using Edison.Server.Persistence.Interfaces;
using Edison.Server.Services.Interfaces;

namespace Edison.Server.Services;

public class VehiculoService : IVehiculoService
{
    private readonly IVehiculoRepository _vehiculoRepository;

    public VehiculoService(IVehiculoRepository vehiculoRepository)
    {
        _vehiculoRepository = vehiculoRepository;
    }

    public StatusCode Alta(VehiculoDto vehiculo, string usuarioCreador)
    {
        if (string.IsNullOrWhiteSpace(vehiculo.NombreModelo) || vehiculo.Precio <= 0 || vehiculo.Stock < 0)
            return StatusCode.InvalidData;

        // Estos campos son responsabilidad del servidor, no se confía en lo que mande el cliente.
        vehiculo.UsuarioCreador = usuarioCreador;
        vehiculo.UnidadesReservadas = 0;
        vehiculo.RutaImagen = null;

        // La unicidad del nombre la garantiza el repositorio de forma atómica; acá no hace falta lock.
        return _vehiculoRepository.TryAdd(vehiculo)
            ? StatusCode.Ok
            : StatusCode.VehicleAlreadyExists;
    }

    public StatusCode PuedeSubirImagen(string nombreModelo, string usuario)
    {
        VehiculoDto? vehiculo = _vehiculoRepository.GetByNombre(nombreModelo);
        if (vehiculo == null)
            return StatusCode.NotFound;

        if (vehiculo.UsuarioCreador != usuario)
            return StatusCode.OperationNotAllowed;

        return StatusCode.Ok;
    }

    public StatusCode AsociarImagen(string nombreModelo, string rutaImagen)
    {
        bool actualizado = _vehiculoRepository.TryUpdate(nombreModelo, v => v.RutaImagen = rutaImagen);
        return actualizado ? StatusCode.Ok : StatusCode.NotFound;
    }
}
