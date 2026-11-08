using System.Globalization;
using Edison.Client.Configuration;
using Edison.Client.Services;
using Edison.Common.Models;
using Edison.Common.Protocol;

namespace Edison.Client.UI;

public class VehicleMenu
{
    private const string DateFormat = "dd/MM/yyyy";
    private readonly VehicleClientService _vehicleService;

    public VehicleMenu(VehicleClientService vehicleService)
    {
        _vehicleService = vehicleService;
    }

    public async Task ShowAddAsync()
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

        VehicleDto vehicle = new VehicleDto
        {
            ModelName = name,
            Description = description,
            Price = price,
            PromisedDeliveryDate = deliveryDate,
            Stock = stock
        };

        StatusCode status = await _vehicleService.AddAsync(vehicle);
        if (status != StatusCode.Ok)
        {
            ShowAddError(name, status);
            return;
        }

        Console.WriteLine($"Modelo '{name}' dado de alta correctamente.");
        if (validatedImagePath == null)
            return;

        StatusCode imageStatus = await _vehicleService.UploadImageAsync(name, validatedImagePath);
        if (imageStatus == StatusCode.Ok)
            Console.WriteLine("Imagen subida correctamente.");
        else
            Console.WriteLine($"El modelo quedó creado, pero la imagen no se pudo subir ({DescribeImageError(imageStatus)}).");
    }

    public async Task ShowUpdateAsync()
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

        VehicleDto data = new VehicleDto
        {
            Description = description,
            Price = price,
            PromisedDeliveryDate = deliveryDate,
            Stock = stock
        };

        StatusCode status = await _vehicleService.UpdateAsync(name, data);
        if (status != StatusCode.Ok)
        {
            ShowUpdateError(name, status);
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

        StatusCode imageStatus = await _vehicleService.UploadImageAsync(name, imagePath);
        if (imageStatus == StatusCode.Ok)
            Console.WriteLine("Imagen actualizada correctamente.");
        else
            Console.WriteLine($"El modelo quedó modificado, pero la imagen no se pudo subir ({DescribeImageError(imageStatus)}).");
    }

    public async Task ShowDeleteAsync()
    {
        Console.WriteLine("\n*** Dar de baja un modelo ***");

        string name = ReadText("Nombre del modelo a eliminar: ");
        if (string.IsNullOrWhiteSpace(name))
        {
            Console.WriteLine("El nombre no puede estar vacío.");
            return;
        }

        string confirmation = ReadText($"¿Confirma eliminar '{name}'? (S/N): ");
        if (!string.Equals(confirmation, "S", StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("Operación cancelada.");
            return;
        }

        StatusCode status = await _vehicleService.DeleteAsync(name);
        switch (status)
        {
            case StatusCode.Ok:
                Console.WriteLine($"Modelo '{name}' eliminado correctamente.");
                break;
            case StatusCode.NotFound:
                Console.WriteLine($"Error: no se encontró el modelo '{name}'.");
                break;
            case StatusCode.OperationNotAllowed:
                Console.WriteLine("Error: solo el creador puede eliminar un modelo sin reservas activas.");
                break;
            case StatusCode.NotAuthenticated:
                Console.WriteLine("Error: debe iniciar sesión para eliminar un modelo.");
                break;
            case StatusCode.InvalidData:
                Console.WriteLine("Error: el servidor rechazó el nombre del modelo.");
                break;
            default:
                Console.WriteLine($"Error inesperado (código {(int)status:D2}).");
                break;
        }
    }

    public async Task ShowDetailAsync()
    {
        Console.WriteLine("\n*** Consultar detalle de un modelo ***");

        string name = ReadText("Nombre del modelo: ");
        if (string.IsNullOrWhiteSpace(name))
        {
            Console.WriteLine("El nombre no puede estar vacío.");
            return;
        }

        var (status, detail) = await _vehicleService.GetDetailAsync(name);
        if (status != StatusCode.Ok)
        {
            switch (status)
            {
                case StatusCode.NotFound:
                    Console.WriteLine($"Error: no se encontró el modelo '{name}'.");
                    break;
                case StatusCode.InvalidData:
                    Console.WriteLine("Error: el servidor rechazó el nombre del modelo.");
                    break;
                default:
                    Console.WriteLine($"Error inesperado (código {(int)status:D2}).");
                    break;
            }
            return;
        }

        Console.WriteLine($"\nModelo:               {detail!.ModelName}");
        Console.WriteLine($"Descripción:          {detail.Description}");
        Console.WriteLine($"Precio:               ${detail.Price}");
        Console.WriteLine($"Entrega prometida:    {detail.PromisedDeliveryDate:dd/MM/yyyy}");
        Console.WriteLine($"Stock total:          {detail.Stock}");
        Console.WriteLine($"Unidades disponibles: {detail.AvailableUnits}");
        Console.WriteLine($"Creador:              {detail.CreatorUsername}");
        Console.WriteLine($"Imagen disponible:    {(detail.HasImage ? "Sí" : "No")}");

        if (!detail.HasImage)
            return;

        string download = ReadText("\n¿Desea descargar la imagen? (S/N): ");
        if (!string.Equals(download, "S", StringComparison.OrdinalIgnoreCase))
            return;

        string folder = ReadText($"Carpeta de destino (Enter para '{ClientConfig.DownloadsFolder}'): ");
        if (string.IsNullOrWhiteSpace(folder))
        {
            folder = ClientConfig.DownloadsFolder;
            Directory.CreateDirectory(folder);
        }

        if (!Directory.Exists(folder))
        {
            Console.WriteLine($"Error: la carpeta '{folder}' no existe.");
            return;
        }

        var (dlStatus, savedPath) = await _vehicleService.DownloadImageAsync(name, folder);
        switch (dlStatus)
        {
            case StatusCode.Ok:
                Console.WriteLine($"Imagen guardada en '{savedPath}'.");
                break;
            case StatusCode.NotFound:
                Console.WriteLine("Error: la imagen no está disponible en el servidor.");
                break;
            default:
                Console.WriteLine($"Error al descargar (código {(int)dlStatus:D2}).");
                break;
        }
    }

    public async Task ShowSearchAsync()
    {
        Console.WriteLine("\n*** Buscar vehículos ***");
        Console.WriteLine("(Presione Enter para omitir un filtro)");

        VehicleFilter filter = new VehicleFilter();

        string modelName = ReadText("Nombre del modelo (parcial): ");
        if (!string.IsNullOrWhiteSpace(modelName))
            filter.ModelName = modelName;

        string minPriceInput = ReadText("Precio mínimo (Enter para omitir): ");
        if (int.TryParse(minPriceInput, out int minPrice) && minPrice > 0)
            filter.MinPrice = minPrice;

        string maxPriceInput = ReadText("Precio máximo (Enter para omitir): ");
        if (int.TryParse(maxPriceInput, out int maxPrice) && maxPrice > 0)
            filter.MaxPrice = maxPrice;

        string onlyAvail = ReadText("¿Solo con stock disponible? (S/N): ");
        filter.OnlyAvailable = string.Equals(onlyAvail, "S", StringComparison.OrdinalIgnoreCase);

        var (status, results) = await _vehicleService.FilterAsync(filter);
        if (status != StatusCode.Ok)
        {
            Console.WriteLine($"Error al buscar vehículos (código {(int)status:D2}).");
            return;
        }

        if (results.Count == 0)
        {
            Console.WriteLine("No se encontraron vehículos con los filtros indicados.");
            return;
        }

        Console.WriteLine($"\n{results.Count} resultado(s):");
        Console.WriteLine(new string('-', 60));
        foreach (var v in results)
        {
            Console.WriteLine($"Modelo:      {v.ModelName}");
            Console.WriteLine($"Precio:      ${v.Price}");
            Console.WriteLine($"Disponibles: {v.AvailableUnits}");
            Console.WriteLine($"Entrega:     {v.PromisedDeliveryDate:dd/MM/yyyy}");
            Console.WriteLine($"Imagen:      {(v.HasImage ? "Sí" : "No")}");
            Console.WriteLine(new string('-', 60));
        }
    }

    private static void ShowUpdateError(string name, StatusCode status)
    {
        switch (status)
        {
            case StatusCode.NotFound:
                Console.WriteLine($"Error: no se encontró el modelo '{name}'.");
                break;
            case StatusCode.OperationNotAllowed:
                Console.WriteLine($"Error: solo el creador del modelo puede modificarlo (código {(int)status:D2}).");
                break;
            case StatusCode.NoStock:
                Console.WriteLine($"Error: no se puede modificar '{name}' porque no tiene unidades disponibles (código {(int)status:D2}).");
                break;
            case StatusCode.InvalidData:
                Console.WriteLine("Error: el nuevo stock debe ser mayor que las reservas existentes.");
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
            case StatusCode.OperationNotAllowed:
                Console.WriteLine($"Error: el nombre '{name}' pertenece a un modelo dado de baja por otro usuario (código {(int)status:D2}).");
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

    private static string DescribeImageError(StatusCode status)
    {
        return status == StatusCode.NoStock
            ? "el modelo no tiene unidades disponibles"
            : $"código {(int)status:D2}";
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
