using System.Globalization;
using Edison.Client.Services;
using Edison.Common.Models;
using Edison.Common.Protocol;

namespace Edison.Client.UI;

public class VehiculoMenu
{
    private const string FormatoFecha = "dd/MM/yyyy";
    private readonly VehiculoClientService _vehiculoService;

    public VehiculoMenu(VehiculoClientService vehiculoService)
    {
        _vehiculoService = vehiculoService;
    }

    public void ShowAlta()
    {
        Console.WriteLine("\n*** Dar de alta un modelo ***");

        string nombre = LeerTexto("Nombre del modelo: ");
        if (string.IsNullOrWhiteSpace(nombre))
        {
            Console.WriteLine("El nombre del modelo no puede estar vacío.");
            return;
        }

        string descripcion = LeerTexto("Descripción: ");

        if (!LeerEntero("Precio: ", minimo: 1, out int precio))
        {
            Console.WriteLine("El precio debe ser un número entero mayor a 0.");
            return;
        }

        if (!LeerFecha($"Fecha de entrega prometida ({FormatoFecha}): ", out DateTime fechaEntrega))
        {
            Console.WriteLine($"La fecha debe tener el formato {FormatoFecha}.");
            return;
        }

        if (!LeerEntero("Stock inicial: ", minimo: 0, out int stock))
        {
            Console.WriteLine("El stock debe ser un número entero mayor o igual a 0.");
            return;
        }

        string rutaImagen = LeerTexto("Ruta de la imagen (Enter para omitir): ");
        string? rutaImagenValidada = null;
        if (!string.IsNullOrWhiteSpace(rutaImagen))
        {
            if (!File.Exists(rutaImagen))
            {
                Console.WriteLine($"No se encontró el archivo '{rutaImagen}'.");
                return;
            }
            rutaImagenValidada = rutaImagen;
        }

        VehiculoDto vehiculo = new VehiculoDto
        {
            NombreModelo = nombre,
            Descripcion = descripcion,
            Precio = precio,
            FechaEntregaPrometida = fechaEntrega,
            Stock = stock
        };

        VehiculoClientService.ResultadoAlta resultado = _vehiculoService.Alta(vehiculo, rutaImagenValidada);
        MostrarResultadoAlta(nombre, resultado);
    }

    private static void MostrarResultadoAlta(string nombre, VehiculoClientService.ResultadoAlta resultado)
    {
        switch (resultado.Vehiculo)
        {
            case StatusCode.Ok:
                Console.WriteLine($"Modelo '{nombre}' dado de alta correctamente.");
                break;
            case StatusCode.VehicleAlreadyExists:
                Console.WriteLine($"Error: ya existe un modelo llamado '{nombre}' (código {(int)resultado.Vehiculo:D2}).");
                return;
            case StatusCode.NotAuthenticated:
                Console.WriteLine("Error: tenés que iniciar sesión para dar de alta un modelo.");
                return;
            case StatusCode.InvalidData:
                Console.WriteLine("Error: el servidor rechazó los datos del modelo.");
                return;
            default:
                Console.WriteLine($"Error inesperado (código {(int)resultado.Vehiculo:D2}).");
                return;
        }

        if (resultado.Imagen == null)
            return;

        if (resultado.Imagen == StatusCode.Ok)
            Console.WriteLine("Imagen subida correctamente.");
        else
            Console.WriteLine($"El modelo quedó creado, pero la imagen no se pudo subir (código {(int)resultado.Imagen:D2}).");
    }

    private static string LeerTexto(string prompt)
    {
        Console.Write(prompt);
        return (Console.ReadLine() ?? string.Empty).Trim();
    }

    private static bool LeerEntero(string prompt, int minimo, out int valor)
    {
        return int.TryParse(LeerTexto(prompt), out valor) && valor >= minimo;
    }

    private static bool LeerFecha(string prompt, out DateTime valor)
    {
        return DateTime.TryParseExact(LeerTexto(prompt), FormatoFecha, CultureInfo.InvariantCulture,
                                      DateTimeStyles.None, out valor);
    }
}
