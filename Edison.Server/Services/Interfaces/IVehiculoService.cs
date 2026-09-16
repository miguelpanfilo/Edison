using Edison.Common.Models;
using Edison.Common.Protocol;

namespace Edison.Server.Services.Interfaces;

public interface IVehiculoService
{
    StatusCode Add(VehiculoDto vehicle, string creatorUsername);

    StatusCode CanUploadImage(string modelName, string username);

    StatusCode SetImage(string modelName, string imagePath, out string? previousImagePath);

    StatusCode Modificar(string modelName, VehiculoDto datosNuevos, string usuarioSolicitante);
}
