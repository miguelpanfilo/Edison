using System.Net.Sockets;
using Edison.Common.Models;
using Edison.Common.Network;
using Edison.Common.Protocol;
using Edison.Server.Services.Interfaces;
using Edison.Server.Storage.Interfaces;

namespace Edison.Server.Network;

public class ClientHandler
{
    private readonly Socket _socket;
    private readonly int _clientId;
    private readonly IAuthService _authService;
    private readonly IVehicleService _vehicleService;
    private readonly IReservationService _reservationService;
    private readonly IHistoryService _historyService;
    private readonly IImageStorage _imageStorage;
    private string? _authenticatedUsername;

    public ClientHandler(Socket socket, int clientId, IAuthService authService, IVehicleService vehicleService, IReservationService reservationService, IHistoryService historyService, IImageStorage imageStorage)
    {
        _socket = socket;
        _clientId = clientId;
        _authService = authService;
        _vehicleService = vehicleService;
        _reservationService = reservationService;
        _historyService = historyService;
        _imageStorage = imageStorage;
    }

    public async Task HandleAsync(CancellationToken cancellationToken = default)
    {
        using var socket = _socket;
        Console.WriteLine($"Cliente #{_clientId} conectado.");
        try
        {
            using var stream = new NetworkStream(socket, ownsSocket: false);
            while (true)
            {
                Message request = await FrameReader.ReadAsync(stream, cancellationToken);
                Console.WriteLine($"Cliente #{_clientId} {DescribeCommand(request.Cmd)}.");

                if (request.Cmd == CommandCode.DownloadImage)
                {
                    await HandleDownloadImageAsync(request, stream, cancellationToken);
                    continue;
                }

                Message response;
                try
                {
                    response = request.Cmd switch
                    {
                        CommandCode.RegisterUser => await HandleRegisterAsync(request),
                        CommandCode.Login => await HandleLoginAsync(request),
                        CommandCode.Logout => await HandleLogoutAsync(request),
                        CommandCode.AddVehicle => await HandleAddVehicleAsync(request),
                        CommandCode.UpdateVehicle => await HandleUpdateVehicleAsync(request),
                        CommandCode.ListVehicles => await HandleListVehiclesAsync(request),
                        CommandCode.DeleteVehicle => await HandleDeleteVehicleAsync(request),
                        CommandCode.UploadImage => await HandleUploadImageAsync(request, stream, cancellationToken),
                        CommandCode.RequestReservation => await HandleRequestReservationAsync(request),
                        CommandCode.CancelReservation => await HandleCancelReservationAsync(request),
                        CommandCode.GetReservations => await HandleGetReservationsAsync(request),
                        CommandCode.GetVehicle => await HandleGetVehicleAsync(request),
                        CommandCode.GetHistory => await HandleGetHistoryAsync(request),
                        _ => BuildResponse(request.Cmd, StatusCode.InvalidData)
                    };
                }
                catch (Exception ex) when (request.Cmd != CommandCode.UploadImage &&
                                           ex is not SocketException && ex is not IOException &&
                                           ex is not OutOfMemoryException && ex is not OperationCanceledException)
                {
                    StatusCode status = ex is FormatException or OverflowException or ArgumentException
                        ? StatusCode.InvalidData
                        : StatusCode.InternalError;
                    Console.WriteLine($"Cliente #{_clientId} solicitud {request.Cmd} falló: {ex.GetType().Name} — {ex.Message}");
                    response = BuildResponse(request.Cmd, status);
                }
                await FrameWriter.WriteAsync(stream, response, cancellationToken);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception ex) when (ex is SocketException or IOException)
        {
            Console.WriteLine($"Cliente #{_clientId} conexión terminada: {ex.Message}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Cliente #{_clientId} error inesperado: {ex.GetType().Name} — {ex.Message}");
        }
        finally
        {
            Console.WriteLine($"Cliente #{_clientId} desconectado.");
        }
    }

    private async Task<Message> HandleLoginAsync(Message request)
    {
        StringReader sr = new StringReader(request.Data);
        string username = FieldDecoder.DecodeText(sr);
        string password = FieldDecoder.DecodeText(sr);

        StatusCode status = await _authService.LoginAsync(username, password);
        if (status == StatusCode.Ok)
        {
            _authenticatedUsername = username;
            await _historyService.RegisterAsync(username, "Login", string.Empty);
        }

        Console.WriteLine($"Login de '{username}'. Estado: {DescribeStatus(status)}");
        return BuildResponse(CommandCode.Login, status);
    }

    private async Task<Message> HandleLogoutAsync(Message request)
    {
        string username = _authenticatedUsername ?? "desconocido";
        StatusCode status = _authService.Logout(username);
        if (status == StatusCode.Ok)
            await _historyService.RegisterAsync(username, "Logout", string.Empty);
        _authenticatedUsername = null;

        Console.WriteLine($"Logout de '{username}'. Estado: {DescribeStatus(status)}");
        return BuildResponse(CommandCode.Logout, status);
    }

    private async Task<Message> HandleRegisterAsync(Message request)
    {
        StringReader sr = new StringReader(request.Data);
        string username = FieldDecoder.DecodeText(sr);
        string password = FieldDecoder.DecodeText(sr);

        StatusCode status = await _authService.RegisterAsync(username, password);
        if (status == StatusCode.Ok)
            await _historyService.RegisterAsync(username, "Register", string.Empty);
        Console.WriteLine($"Registro de '{username}'. Estado: {DescribeStatus(status)}");

        return BuildResponse(CommandCode.RegisterUser, status);
    }

    private async Task<Message> HandleAddVehicleAsync(Message request)
    {
        if (!IsAuthenticated())
            return BuildResponse(CommandCode.AddVehicle, StatusCode.NotAuthenticated);

        VehicleDto vehicle;
        try
        {
            vehicle = VehicleCodec.DecodeAdd(new StringReader(request.Data));
        }
        catch (FormatException)
        {
            return BuildResponse(CommandCode.AddVehicle, StatusCode.InvalidData);
        }

        StatusCode status = await _vehicleService.AddAsync(vehicle, _authenticatedUsername!);
        if (status == StatusCode.Ok)
            await _historyService.RegisterAsync(_authenticatedUsername!, "AddVehicle", vehicle.ModelName);
        Console.WriteLine($"Alta de modelo '{vehicle.ModelName}' por '{_authenticatedUsername}'. Estado: {DescribeStatus(status)}");

        return BuildResponse(CommandCode.AddVehicle, status);
    }

    private async Task<Message> HandleListVehiclesAsync(Message request)
    {
        if (!IsAuthenticated())
            return BuildResponse(CommandCode.ListVehicles, StatusCode.NotAuthenticated);

        VehicleFilter filter;
        try
        {
            filter = VehicleCodec.DecodeFilter(new StringReader(request.Data));
        }
        catch (FormatException)
        {
            return BuildResponse(CommandCode.ListVehicles, StatusCode.InvalidData);
        }

        IReadOnlyList<VehicleDto> vehicles = await _vehicleService.FilterAsync(filter);
        Console.WriteLine($"Cliente #{_clientId} listó vehículos ({vehicles.Count} resultado/s).");

        return new Message
        {
            Header = "RES",
            Cmd = CommandCode.ListVehicles,
            Data = FieldEncoder.EncodeInt((int)StatusCode.Ok, 2) + VehicleCodec.EncodeVehicleList(vehicles)
        };
    }

    private async Task<Message> HandleUpdateVehicleAsync(Message request)
    {
        if (!IsAuthenticated())
            return BuildResponse(CommandCode.UpdateVehicle, StatusCode.NotAuthenticated);

        VehicleCodec.VehicleUpdate update;
        try
        {
            update = VehicleCodec.DecodeUpdate(new StringReader(request.Data));
        }
        catch (FormatException)
        {
            return BuildResponse(CommandCode.UpdateVehicle, StatusCode.InvalidData);
        }

        VehicleDto newData = new VehicleDto
        {
            Description = update.Description,
            Price = update.Price,
            PromisedDeliveryDate = update.PromisedDeliveryDate,
            Stock = update.Stock
        };

        string modelName = await CanonicalModelNameAsync(update.ModelName);
        StatusCode status = await _vehicleService.UpdateAsync(modelName, newData, _authenticatedUsername!);
        if (status == StatusCode.Ok)
            await _historyService.RegisterAsync(_authenticatedUsername!, "UpdateVehicle", modelName);
        Console.WriteLine($"Modificación de '{modelName}' por '{_authenticatedUsername}'. Estado: {DescribeStatus(status)}");

        return BuildResponse(CommandCode.UpdateVehicle, status);
    }

    private async Task<Message> HandleUploadImageAsync(Message request, Stream stream, CancellationToken cancellationToken)
    {
        VehicleCodec.ImageUpload upload;
        try
        {
            upload = VehicleCodec.DecodeUploadImage(new StringReader(request.Data));
        }
        catch (FormatException)
        {
            throw new InvalidDataException("Trama de subida de imagen malformada: no se puede saber cuántos bytes siguen, se cierra la conexión.");
        }

        string modelName = await CanonicalModelNameAsync(upload.ModelName);
        StatusCode status = IsAuthenticated() ? await _vehicleService.CanUploadImageAsync(modelName, _authenticatedUsername!) : StatusCode.NotAuthenticated;

        if (status != StatusCode.Ok)
        {
            await FileTransfer.DiscardAsync(stream, upload.SizeInBytes, cancellationToken);
            Console.WriteLine($"Imagen para '{modelName}' rechazada. Estado: {DescribeStatus(status)}");
            return BuildResponse(CommandCode.UploadImage, status);
        }

        string path = _imageStorage.PathFor(modelName, upload.Extension);
        string tempPath = path + ".tmp";
        FileStream file;
        try
        {
            file = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None, FileTransfer.BlockSize, FileOptions.Asynchronous);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.WriteLine($"No se pudo crear '{tempPath}': {ex.Message}");
            await FileTransfer.DiscardAsync(stream, upload.SizeInBytes, cancellationToken);
            return BuildResponse(CommandCode.UploadImage, StatusCode.InternalError);
        }

        try
        {
            await using (file)
            {
                await FileTransfer.ReceiveAsync(stream, file, upload.SizeInBytes, cancellationToken);
            }
        }
        catch
        {
            Console.WriteLine($"Imagen '{tempPath}' incompleta, se elimina.");
            _imageStorage.Delete(tempPath);
            throw;
        }

        File.Move(tempPath, path, overwrite: true);
        var (imageStatus, previousImagePath) = await _vehicleService.SetImageAsync(modelName, path);
        if (previousImagePath != null && previousImagePath != path)
            _imageStorage.Delete(previousImagePath);

        Console.WriteLine($"Imagen de '{modelName}' guardada en '{path}' ({upload.SizeInBytes} bytes). Estado: {DescribeStatus(imageStatus)}");

        return BuildResponse(CommandCode.UploadImage, imageStatus);
    }

    private async Task<Message> HandleDeleteVehicleAsync(Message request)
    {
        if (!IsAuthenticated())
            return BuildResponse(CommandCode.DeleteVehicle, StatusCode.NotAuthenticated);

        string modelName;
        try
        {
            modelName = VehicleCodec.DecodeDelete(new StringReader(request.Data));
        }
        catch (FormatException)
        {
            return BuildResponse(CommandCode.DeleteVehicle, StatusCode.InvalidData);
        }

        modelName = await CanonicalModelNameAsync(modelName);
        StatusCode status = await _vehicleService.DeleteAsync(modelName, _authenticatedUsername!);
        if (status == StatusCode.Ok)
            await _historyService.RegisterAsync(_authenticatedUsername!, "DeleteVehicle", modelName);
        Console.WriteLine($"Baja de modelo '{modelName}' por '{_authenticatedUsername}'. Estado: {DescribeStatus(status)}");

        return BuildResponse(CommandCode.DeleteVehicle, status);
    }

    private async Task<Message> HandleGetVehicleAsync(Message request)
    {
        string modelName;
        try
        {
            modelName = VehicleCodec.DecodeGetVehicleRequest(new StringReader(request.Data));
        }
        catch (FormatException)
        {
            return BuildResponse(CommandCode.GetVehicle, StatusCode.InvalidData);
        }

        VehicleDto? vehicle = await _vehicleService.GetDetailAsync(modelName);
        if (vehicle == null)
            return BuildResponse(CommandCode.GetVehicle, StatusCode.NotFound);

        string detail = FieldEncoder.EncodeInt((int)StatusCode.Ok, 2) + VehicleCodec.EncodeVehicleDetail(vehicle);
        Console.WriteLine($"Consulta de detalle de '{modelName}' por cliente #{_clientId}.");

        return new Message { Header = "RES", Cmd = CommandCode.GetVehicle, Data = detail };
    }

    private async Task HandleDownloadImageAsync(Message request, Stream stream, CancellationToken cancellationToken)
    {
        string modelName;
        try
        {
            modelName = VehicleCodec.DecodeGetVehicleRequest(new StringReader(request.Data));
        }
        catch (FormatException)
        {
            await FrameWriter.WriteAsync(stream, BuildResponse(CommandCode.DownloadImage, StatusCode.InvalidData), cancellationToken);
            return;
        }

        VehicleDto? vehicle = await _vehicleService.GetDetailAsync(modelName);
        if (vehicle?.ImagePath == null || !File.Exists(vehicle.ImagePath))
        {
            await FrameWriter.WriteAsync(stream, BuildResponse(CommandCode.DownloadImage, StatusCode.NotFound), cancellationToken);
            return;
        }

        FileInfo fileInfo = new FileInfo(vehicle.ImagePath);
        string meta = FieldEncoder.EncodeInt((int)StatusCode.Ok, 2) + VehicleCodec.EncodeDownloadImageMeta(fileInfo.Extension, fileInfo.Length);

        await FrameWriter.WriteAsync(stream, new Message { Header = "RES", Cmd = CommandCode.DownloadImage, Data = meta }, cancellationToken);

        await using FileStream source = new FileStream(fileInfo.FullName, FileMode.Open, FileAccess.Read,
            FileShare.Read, FileTransfer.BlockSize, FileOptions.Asynchronous);
        await FileTransfer.SendAsync(stream, source, fileInfo.Length, cancellationToken);

        Console.WriteLine($"Imagen de '{modelName}' enviada a cliente #{_clientId} ({fileInfo.Length} bytes).");
    }

    private async Task<Message> HandleRequestReservationAsync(Message request)
    {
        if (!IsAuthenticated())
            return BuildResponse(CommandCode.RequestReservation, StatusCode.NotAuthenticated);

        string modelName;
        try
        {
            modelName = ReservationCodec.DecodeRequest(new StringReader(request.Data));
        }
        catch (FormatException)
        {
            return BuildResponse(CommandCode.RequestReservation, StatusCode.InvalidData);
        }

        modelName = await CanonicalModelNameAsync(modelName);
        var (status, reservationId) = await _reservationService.RequestReservationAsync(modelName,
            _authenticatedUsername!);
        if (status == StatusCode.Ok)
            await _historyService.RegisterAsync(_authenticatedUsername!, "RequestReservation", modelName);

        Console.WriteLine($"Reserva de '{modelName}' por '{_authenticatedUsername}'. Estado: {DescribeStatus(status)}");

        if (status != StatusCode.Ok)
            return BuildResponse(CommandCode.RequestReservation, status);

        string data = FieldEncoder.EncodeInt((int)StatusCode.Ok, 2) + ReservationCodec.EncodeConfirmation(reservationId);
        return new Message { Header = "RES", Cmd = CommandCode.RequestReservation, Data = data };
    }

    private async Task<Message> HandleGetHistoryAsync(Message request)
    {
        if (!IsAuthenticated())
            return BuildResponse(CommandCode.GetHistory, StatusCode.NotAuthenticated);

        IReadOnlyList<ActivityDto> activities = await _historyService.GetByUsernameAsync(_authenticatedUsername!);
        string data = FieldEncoder.EncodeInt((int)StatusCode.Ok, 2) + ActivityCodec.EncodeActivityList(activities);

        Console.WriteLine($"Historial de '{_authenticatedUsername}' consultado ({activities.Count} actividad/es).");

        return new Message { Header = "RES", Cmd = CommandCode.GetHistory, Data = data };
    }

    private async Task<Message> HandleCancelReservationAsync(Message request)
    {
        if (!IsAuthenticated())
            return BuildResponse(CommandCode.CancelReservation, StatusCode.NotAuthenticated);

        Guid reservationId;
        try
        {
            reservationId = ReservationCodec.DecodeCancellation(new StringReader(request.Data));
        }
        catch (FormatException)
        {
            return BuildResponse(CommandCode.CancelReservation, StatusCode.InvalidData);
        }

        StatusCode status = await _reservationService.CancelReservationAsync(reservationId, _authenticatedUsername!);
        if (status == StatusCode.Ok)
            await _historyService.RegisterAsync(_authenticatedUsername!, "CancelReservation", reservationId.ToString());

        Console.WriteLine($"Cancelación de reserva '{reservationId}' por '{_authenticatedUsername}'. Estado: {DescribeStatus(status)}");
        return BuildResponse(CommandCode.CancelReservation, status);
    }

    private async Task<Message> HandleGetReservationsAsync(Message request)
    {
        if (!IsAuthenticated())
            return BuildResponse(CommandCode.GetReservations, StatusCode.NotAuthenticated);

        IReadOnlyList<ReservationDto> reservations = await
            _reservationService.GetReservationsAsync(_authenticatedUsername!);
        string data = FieldEncoder.EncodeInt((int)StatusCode.Ok, 2) + ReservationCodec.EncodeReservationList(reservations);

        Console.WriteLine($"Reservas de '{_authenticatedUsername}' consultadas ({reservations.Count} reserva/s).");
        return new Message { Header = "RES", Cmd = CommandCode.GetReservations, Data = data };
    }

    private bool IsAuthenticated() => _authenticatedUsername != null;

    private async Task<string> CanonicalModelNameAsync(string modelName)
    {
        VehicleDto? vehicle = await _vehicleService.GetDetailAsync(modelName);
        return vehicle?.ModelName ?? modelName;
    }

    private static string DescribeStatus(StatusCode status)
    {
        switch (status)
        {
            case StatusCode.Ok:return "Ok";
            case StatusCode.UserAlreadyExists:return "Usuario ya existe";
            case StatusCode.InvalidCredentials:return "Credenciales inválidas";
            case StatusCode.NotAuthenticated:return "No autenticado";
            case StatusCode.NotFound:return "No encontrado";
            case StatusCode.NoStock:return "Sin stock";
            case StatusCode.OperationNotAllowed: return "Operación no permitida";
            case StatusCode.InvalidData:return "Datos inválidos";
            case StatusCode.VehicleAlreadyExists:return "Modelo ya existe";
            case StatusCode.InternalError:return "Error interno";
            default: return status.ToString();
        }
    }

    private static string DescribeCommand(CommandCode cmd)
    {
        switch (cmd)
        {
            case CommandCode.RegisterUser: return "solicita registrar usuario";
            case CommandCode.Login: return "solicita iniciar sesión";
            case CommandCode.Logout: return "solicita cerrar sesión";
            case CommandCode.AddVehicle: return "solicita dar de alta un modelo";
            case CommandCode.UpdateVehicle: return "solicita modificar un modelo";
            case CommandCode.ListVehicles: return "solicita listar/filtrar vehículos";
            case CommandCode.DeleteVehicle: return "solicita dar de baja un modelo";
            case CommandCode.UploadImage: return "envía la imagen de un modelo";
            case CommandCode.RequestReservation: return "solicita una reserva";
            case CommandCode.CancelReservation: return "solicita cancelar una reserva";
            case CommandCode.GetReservations: return "consulta sus reservas";
            case CommandCode.GetHistory: return "consulta su historial";
            case CommandCode.GetVehicle: return "consulta detalle de un modelo";
            case CommandCode.DownloadImage: return "descarga la imagen de un modelo";
            default:return cmd.ToString();
        }
    }

    private static Message BuildResponse(CommandCode cmd, StatusCode status) => new Message
    {
        Header = "RES",
        Cmd = cmd,
        Data = FieldEncoder.EncodeInt((int)status, 2)
    };
}
