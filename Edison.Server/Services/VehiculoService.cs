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

        vehiculo.UsuarioCreador = usuarioCreador;
        vehiculo.UnidadesReservadas = 0;
        vehiculo.RutaImagen = null;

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

    public StatusCode Modificar(string nombreModelo, VehiculoDto datosNuevos, string usuarioSolicitante)
    {
        VehiculoDto? vehiculo = _vehiculoRepository.GetByNombre(nombreModelo);
        if (vehiculo == null)
            return StatusCode.NotFound;

        if (vehiculo.UsuarioCreador != usuarioSolicitante)
            return StatusCode.OperationNotAllowed;

        if (datosNuevos.Stock < vehiculo.UnidadesReservadas)
            return StatusCode.InvalidData;

        _vehiculoRepository.TryUpdate(nombreModelo, v =>
        {
            v.Descripcion = datosNuevos.Descripcion;
            v.Precio = datosNuevos.Precio;
            v.FechaEntregaPrometida = datosNuevos.FechaEntregaPrometida;
            v.Stock = datosNuevos.Stock;
        });

        return StatusCode.Ok;
    }

    public IReadOnlyList<VehiculoDto> Listar() => Filtrar(new FiltroVehiculo());

    public IReadOnlyList<VehiculoDto> Filtrar(FiltroVehiculo filtro)
    {
        IEnumerable<VehiculoDto> resultado = _vehiculoRepository.GetAll();

        if (!string.IsNullOrWhiteSpace(filtro.Nombre))
            resultado = resultado.Where(v => v.NombreModelo.Contains(filtro.Nombre, StringComparison.OrdinalIgnoreCase));

        if (filtro.PrecioMinimo > 0)
            resultado = resultado.Where(v => v.Precio >= filtro.PrecioMinimo);

        if (filtro.PrecioMaximo > 0)
            resultado = resultado.Where(v => v.Precio <= filtro.PrecioMaximo);

        if (filtro.SoloDisponibles)
            resultado = resultado.Where(v => v.Stock - v.UnidadesReservadas > 0);

        return resultado.ToList();
    }
}
