using Edison.Common.Models;
using Edison.Common.Protocol;

namespace Edison.Server.Services.Interfaces;

public interface IVehiculoService
{
    /// <summary>Valida y da de alta el vehículo a nombre de <paramref name="usuarioCreador"/>.</summary>
    StatusCode Alta(VehiculoDto vehiculo, string usuarioCreador);

    /// <summary>Verifica que el modelo exista y que <paramref name="usuario"/> sea su creador.</summary>
    StatusCode PuedeSubirImagen(string nombreModelo, string usuario);

    /// <summary>Asocia la ruta de la imagen ya guardada al modelo.</summary>
    StatusCode AsociarImagen(string nombreModelo, string rutaImagen);
}
