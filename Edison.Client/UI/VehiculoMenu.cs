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

        StatusCode status = _vehiculoService.Alta(vehiculo);
        if (status != StatusCode.Ok)
        {
            MostrarErrorAlta(nombre, status);
            return;
        }

        Console.WriteLine($"Modelo '{nombre}' dado de alta correctamente.");
        if (rutaImagenValidada == null)
            return;

        StatusCode statusImagen = _vehiculoService.SubirImagen(nombre, rutaImagenValidada);
        if (statusImagen == StatusCode.Ok)
            Console.WriteLine("Imagen subida correctamente.");
        else
            Console.WriteLine($"El modelo quedó creado, pero la imagen no se pudo subir (código {(int)statusImagen:D2}).");
    }

    public void ShowBuscar()
    {
        Console.WriteLine("\n*** Buscar vehículos ***");
        Console.WriteLine("(Enter / 0 en cada campo para no filtrar por ese criterio)");

        string nombre = LeerTexto("Nombre contiene: ");

        int precioMin = 0;
        string precioMinStr = LeerTexto("Precio mínimo (0 = sin filtro): ");
        if (!string.IsNullOrWhiteSpace(precioMinStr))
            int.TryParse(precioMinStr, out precioMin);

        int precioMax = 0;
        string precioMaxStr = LeerTexto("Precio máximo (0 = sin filtro): ");
        if (!string.IsNullOrWhiteSpace(precioMaxStr))
            int.TryParse(precioMaxStr, out precioMax);

        Console.Write("¿Solo con unidades disponibles? (s/n): ");
        bool soloDisponibles = (Console.ReadLine() ?? string.Empty).Trim().ToLower() == "s";

        FiltroVehiculo filtro = new FiltroVehiculo
        {
            Nombre = nombre,
            PrecioMinimo = precioMin,
            PrecioMaximo = precioMax,
            SoloDisponibles = soloDisponibles
        };

        StatusCode status = _vehiculoService.Filtrar(filtro, out List<VehiculoDto> vehiculos);

        if (status != StatusCode.Ok)
        {
            Console.WriteLine($"Error al obtener el catálogo (código {(int)status:D2}).");
            return;
        }

        if (vehiculos.Count == 0)
        {
            Console.WriteLine("No se encontraron vehículos con esos criterios.");
            return;
        }

        Console.WriteLine($"\n{vehiculos.Count} vehículo/s encontrado/s:\n");
        Console.WriteLine($"{"Modelo",-25} {"Precio",10} {"Stock",6} {"Reservas",9} {"Disponibles",12} {"Creador",-15} {"Entrega",12}");
        Console.WriteLine(new string('-', 95));

        foreach (VehiculoDto v in vehiculos)
        {
            int disponibles = v.Stock - v.UnidadesReservadas;
            Console.WriteLine($"{v.NombreModelo,-25} {v.Precio,10} {v.Stock,6} {v.UnidadesReservadas,9} {disponibles,12} {v.UsuarioCreador,-15} {v.FechaEntregaPrometida:dd/MM/yyyy,12}");
        }
    }

    public void ShowModificar()
    {
        Console.WriteLine("\n*** Modificar un modelo ***");

        string nombre = LeerTexto("Nombre del modelo a modificar: ");
        if (string.IsNullOrWhiteSpace(nombre))
        {
            Console.WriteLine("El nombre no puede estar vacío.");
            return;
        }

        string descripcion = LeerTexto("Nueva descripción: ");

        if (!LeerEntero("Nuevo precio: ", minimo: 1, out int precio))
        {
            Console.WriteLine("El precio debe ser un número entero mayor a 0.");
            return;
        }

        if (!LeerFecha($"Nueva fecha de entrega ({FormatoFecha}): ", out DateTime fechaEntrega))
        {
            Console.WriteLine($"La fecha debe tener el formato {FormatoFecha}.");
            return;
        }

        if (!LeerEntero("Nuevo stock: ", minimo: 0, out int stock))
        {
            Console.WriteLine("El stock debe ser un número entero mayor o igual a 0.");
            return;
        }

        VehiculoDto datos = new VehiculoDto
        {
            Descripcion = descripcion,
            Precio = precio,
            FechaEntregaPrometida = fechaEntrega,
            Stock = stock
        };

        StatusCode status = _vehiculoService.Modificar(nombre, datos);
        if (status != StatusCode.Ok)
        {
            MostrarErrorModificar(nombre, status);
            return;
        }

        Console.WriteLine($"Modelo '{nombre}' modificado correctamente.");

        string rutaImagen = LeerTexto("Ruta de la nueva imagen (Enter para omitir): ");
        if (string.IsNullOrWhiteSpace(rutaImagen))
            return;

        if (!File.Exists(rutaImagen))
        {
            Console.WriteLine($"No se encontró el archivo '{rutaImagen}'.");
            return;
        }

        StatusCode statusImagen = _vehiculoService.SubirImagen(nombre, rutaImagen);
        if (statusImagen == StatusCode.Ok)
            Console.WriteLine("Imagen actualizada correctamente.");
        else
            Console.WriteLine($"El modelo quedó modificado, pero la imagen no se pudo subir (código {(int)statusImagen:D2}).");
    }

    private static void MostrarErrorModificar(string nombre, StatusCode status)
    {
        switch (status)
        {
            case StatusCode.NotFound:
                Console.WriteLine($"Error: no se encontró el modelo '{nombre}'.");
                break;
            case StatusCode.OperationNotAllowed:
                Console.WriteLine($"Error: solo el creador del modelo puede modificarlo (código {(int)status:D2}).");
                break;
            case StatusCode.InvalidData:
                Console.WriteLine("Error: el nuevo stock es menor que las reservas existentes.");
                break;
            case StatusCode.NotAuthenticated:
                Console.WriteLine("Error: debe iniciar sesión para modificar un modelo.");
                break;
            default:
                Console.WriteLine($"Error inesperado (código {(int)status:D2}).");
                break;
        }
    }

    private static void MostrarErrorAlta(string nombre, StatusCode status)
    {
        switch (status)
        {
            case StatusCode.VehicleAlreadyExists:
                Console.WriteLine($"Error: ya existe un modelo llamado '{nombre}' (código {(int)status:D2}).");
                break;
            case StatusCode.NotAuthenticated:
                Console.WriteLine("Error: debe iniciar sesión para dar de alta un modelo.");
                break;
            case StatusCode.InvalidData:
                Console.WriteLine("Error: el servidor rechazó los datos del modelo.");
                break;
            default:
                Console.WriteLine($"Error inesperado (código {(int)status:D2}).");
                break;
        }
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
