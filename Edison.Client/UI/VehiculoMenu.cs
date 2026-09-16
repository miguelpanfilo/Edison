using System.Globalization;
using Edison.Client.Services;
using Edison.Common.Models;
using Edison.Common.Protocol;

namespace Edison.Client.UI;

public class VehiculoMenu
{
    private const string DateFormat = "dd/MM/yyyy";
    private readonly VehiculoClientService _vehicleService;

    public VehiculoMenu(VehiculoClientService vehicleService)
    {
        _vehicleService = vehicleService;
    }

    public void ShowAdd()
    {
        Console.WriteLine("\n*** Dar de alta un modelo ***");

        string name = ReadText("Nombre del modelo: ");
        if (string.IsNullOrWhiteSpace(name))
        {
            Console.WriteLine("El nombre del modelo no puede estar vacío.");
            return;
        }

        string description = ReadText("Descripción: ");

        if (!ReadInt("Precio: ", min: 1, out int price))
        {
            Console.WriteLine("El precio debe ser un número entero mayor a 0.");
            return;
        }

        if (!ReadDate($"Fecha de entrega prometida ({DateFormat}): ", out DateTime deliveryDate))
        {
            Console.WriteLine($"La fecha debe tener el formato {DateFormat}.");
            return;
        }

        if (!ReadInt("Stock inicial: ", min: 0, out int stock))
        {
            Console.WriteLine("El stock debe ser un número entero mayor o igual a 0.");
            return;
        }

        string imagePath = ReadText("Ruta de la imagen (Enter para omitir): ");
        string? validatedImagePath = null;
        if (!string.IsNullOrWhiteSpace(imagePath))
        {
            if (!File.Exists(imagePath))
            {
                Console.WriteLine($"No se encontró el archivo '{imagePath}'.");
                return;
            }
            validatedImagePath = imagePath;
        }

        VehiculoDto vehicle = new VehiculoDto
        {
            NombreModelo = name,
            Descripcion = description,
            Precio = price,
            FechaEntregaPrometida = deliveryDate,
            Stock = stock
        };

        StatusCode status = _vehicleService.Add(vehicle);
        if (status != StatusCode.Ok)
        {
            ShowAddError(name, status);
            return;
        }

        Console.WriteLine($"Modelo '{name}' dado de alta correctamente.");
        if (validatedImagePath == null)
            return;

        StatusCode imageStatus = _vehicleService.UploadImage(name, validatedImagePath);
        if (imageStatus == StatusCode.Ok)
            Console.WriteLine("Imagen subida correctamente.");
        else
            Console.WriteLine($"El modelo quedó creado, pero la imagen no se pudo subir (código {(int)imageStatus:D2}).");
    }

    public void ShowModificar()
    {
        Console.WriteLine("\n*** Modificar un modelo ***");

        string name = ReadText("Nombre del modelo a modificar: ");
        if (string.IsNullOrWhiteSpace(name))
        {
            Console.WriteLine("El nombre no puede estar vacío.");
            return;
        }

        string description = ReadText("Nueva descripción: ");

        if (!ReadInt("Nuevo precio: ", min: 1, out int price))
        {
            Console.WriteLine("El precio debe ser un número entero mayor a 0.");
            return;
        }

        if (!ReadDate($"Nueva fecha de entrega ({DateFormat}): ", out DateTime deliveryDate))
        {
            Console.WriteLine($"La fecha debe tener el formato {DateFormat}.");
            return;
        }

        if (!ReadInt("Nuevo stock: ", min: 0, out int stock))
        {
            Console.WriteLine("El stock debe ser un número entero mayor o igual a 0.");
            return;
        }

        VehiculoDto datos = new VehiculoDto
        {
            Descripcion = description,
            Precio = price,
            FechaEntregaPrometida = deliveryDate,
            Stock = stock
        };

        StatusCode status = _vehicleService.Modificar(name, datos);
        if (status != StatusCode.Ok)
        {
            MostrarErrorModificar(name, status);
            return;
        }

        Console.WriteLine($"Modelo '{name}' modificado correctamente.");

        string imagePath = ReadText("Ruta de la nueva imagen (Enter para omitir): ");
        if (string.IsNullOrWhiteSpace(imagePath))
            return;

        if (!File.Exists(imagePath))
        {
            Console.WriteLine($"No se encontró el archivo '{imagePath}'.");
            return;
        }

        StatusCode imageStatus = _vehicleService.UploadImage(name, imagePath);
        if (imageStatus == StatusCode.Ok)
            Console.WriteLine("Imagen actualizada correctamente.");
        else
            Console.WriteLine($"El modelo quedó modificado, pero la imagen no se pudo subir (código {(int)imageStatus:D2}).");
    }

    private static void MostrarErrorModificar(string name, StatusCode status)
    {
        switch (status)
        {
            case StatusCode.NotFound:
                Console.WriteLine($"Error: no se encontró el modelo '{name}'.");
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

    private static void ShowAddError(string name, StatusCode status)
    {
        switch (status)
        {
            case StatusCode.VehicleAlreadyExists:
                Console.WriteLine($"Error: ya existe un modelo llamado '{name}' (código {(int)status:D2}).");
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

    private static string ReadText(string prompt)
    {
        Console.Write(prompt);
        return (Console.ReadLine() ?? string.Empty).Trim();
    }

    private static bool ReadInt(string prompt, int min, out int value)
    {
        return int.TryParse(ReadText(prompt), out value) && value >= min;
    }

    private static bool ReadDate(string prompt, out DateTime value)
    {
        return DateTime.TryParseExact(ReadText(prompt), DateFormat, CultureInfo.InvariantCulture,
                                      DateTimeStyles.None, out value);
    }
}
