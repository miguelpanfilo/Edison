using System.Text.Json;
using System.Text.Json.Serialization;

namespace Edison.Statistics.Persistence;

public class JsonStatisticsStore
{
    private const int SupportedContractVersion = 1;

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) }
    };

    private readonly string _path;
    private readonly string _tempPath;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private StatisticsState? _state;
    private bool _failed;

    public JsonStatisticsStore(string path)
    {
        _path = Path.GetFullPath(path);
        _tempPath = _path + ".tmp";
    }

    public string FilePath => _path;

    // Returns null only when the file does not exist. A file that exists but cannot be read or
    // validated is an error: treating it as missing would replace the history with a new snapshot.
    public async Task<StatisticsState?> LoadAsync()
    {
        await _lock.WaitAsync();
        try
        {
            if (!File.Exists(_path))
                return null;

            StatisticsState? state;
            try
            {
                await using FileStream stream = new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.Read);
                state = await JsonSerializer.DeserializeAsync<StatisticsState>(stream, Options);
            }
            catch (JsonException ex)
            {
                throw new StatisticsStoreException($"El archivo de estadísticas '{_path}' está dañado: {ex.Message.TrimEnd('.')}.", isCorrupted: true, ex);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                throw new StatisticsStoreException($"No se pudo leer el archivo de estadísticas '{_path}': {ex.Message.TrimEnd('.')}.", innerException: ex);
            }

            string? error = Validate(state);
            if (error != null)
                throw new StatisticsStoreException($"El archivo de estadísticas '{_path}' está dañado: {error}", isCorrupted: true);

            _state = state;
            return state;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task InitializeAsync(StatisticsState state)
    {
        await _lock.WaitAsync();
        try
        {
            await WriteAsync(state);
            _state = state;
        }
        finally
        {
            _lock.Release();
        }
    }

    // Applies an event and records its id in a single write. Returns false if the event was already processed.
    public async Task<bool> UpdateAsync(Guid eventId, Action<StatisticsState> apply)
    {
        await _lock.WaitAsync();
        try
        {
            StatisticsState state = CurrentState();
            if (state.ProcessedEventIds.Contains(eventId))
                return false;

            apply(state);
            state.ProcessedEventIds.Add(eventId);
            try
            {
                await WriteAsync(state);
            }
            catch
            {
                // The memory now differs from the file: stop accepting work until a restart reloads the file.
                _failed = true;
                throw;
            }
            return true;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<T> ReadAsync<T>(Func<StatisticsState, T> query)
    {
        await _lock.WaitAsync();
        try
        {
            return query(CurrentState());
        }
        finally
        {
            _lock.Release();
        }
    }

    private StatisticsState CurrentState()
    {
        if (_failed)
            throw new StatisticsStoreException($"El estado en memoria no coincide con '{_path}' porque falló una escritura. Reinicie el servicio.");
        return _state ?? throw new InvalidOperationException("El estado de estadísticas no fue cargado.");
    }

    // Writes a temporary file, flushes it to disk and renames it over the real one. The rename replaces
    // the file in one step, so a crash leaves either the previous version or the new one, never a partial file.
    private async Task WriteAsync(StatisticsState state)
    {
        byte[] content = JsonSerializer.SerializeToUtf8Bytes(state, Options);
        try
        {
            string? folder = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(folder))
                Directory.CreateDirectory(folder);

            await using (FileStream stream = new FileStream(_tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                await stream.WriteAsync(content);
                stream.Flush(flushToDisk: true);
            }
            File.Move(_tempPath, _path, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new StatisticsStoreException($"No se pudo guardar el archivo de estadísticas '{_path}': {ex.Message.TrimEnd('.')}.", innerException: ex);
        }
    }

    private static string? Validate(StatisticsState? state)
    {
        if (state == null)
            return "el contenido es null.";
        if (state.ContractVersion != SupportedContractVersion)
            return $"versión de contrato {state.ContractVersion} no soportada.";
        if (state.SnapshotTakenAt == default)
            return "falta la fecha del snapshot.";
        if (state.Vehicles == null || state.Reservations == null || state.Sales == null || state.ProcessedEventIds == null)
            return "falta una de las secciones vehicles, reservations, sales o processedEventIds.";

        foreach (KeyValuePair<string, VehicleRecord> entry in state.Vehicles)
        {
            if (entry.Value == null || entry.Value.ModelName != entry.Key || entry.Value.Version <= 0)
                return $"el vehículo '{entry.Key}' es inválido.";
        }
        foreach (KeyValuePair<Guid, ReservationRecord> entry in state.Reservations)
        {
            if (entry.Value == null || entry.Value.ReservationId != entry.Key || entry.Value.Version <= 0
                || string.IsNullOrWhiteSpace(entry.Value.VehicleModelName) || string.IsNullOrWhiteSpace(entry.Value.RequestingUsername))
                return $"la reserva '{entry.Key}' es inválida.";
        }
        foreach (KeyValuePair<Guid, SaleRecord> entry in state.Sales)
        {
            if (entry.Value == null || entry.Value.SaleId != entry.Key || entry.Value.ReservationVersion <= 0
                || entry.Value.VehicleModelName == null || entry.Value.VehicleDescription == null || entry.Value.BuyerUsername == null)
                return $"la venta '{entry.Key}' es inválida.";
        }
        return null;
    }
}
