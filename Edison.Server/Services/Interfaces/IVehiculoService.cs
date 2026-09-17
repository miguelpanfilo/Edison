using Edison.Common.Models;
using Edison.Common.Protocol;

namespace Edison.Server.Services.Interfaces;

public interface IVehiculoService
{
    StatusCode Alta(VehiculoDto vehiculo, string usuarioCreador);

    StatusCode PuedeSubirImagen(string nombreModelo, string usuario);

    StatusCode AsociarImagen(string nombreModelo, string rutaImagen);

    StatusCode Modificar(string nombreModelo, VehiculoDto datosNuevos, string usuarioSolicitante);

    IReadOnlyList<VehiculoDto> Listar();

    IReadOnlyList<VehiculoDto> Filtrar(FiltroVehiculo filtro);
}
