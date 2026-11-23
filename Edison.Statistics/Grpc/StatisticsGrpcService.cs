using System.Threading.Channels;
using Edison.Grpc.Statistics;
using Edison.Statistics.Persistence;
using Edison.Statistics.Projections;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using GrpcModelStatistics = Edison.Grpc.Statistics.ModelStatistics;
using GrpcModelSummary = Edison.Grpc.Statistics.ModelSummary;
using ModelStatistics = Edison.Statistics.Projections.ModelStatistics;
using ModelSummary = Edison.Statistics.Projections.ModelSummary;

namespace Edison.Statistics.Grpc;

public class StatisticsGrpcService : Edison.Grpc.Statistics.Statistics.StatisticsBase
{
    private static int _activeSubscriptions;

    private readonly JsonStatisticsStore _store;
    private readonly StatisticsChangeNotifier _notifier;
    private readonly IHostApplicationLifetime _lifetime;

    public StatisticsGrpcService(JsonStatisticsStore store, StatisticsChangeNotifier notifier, IHostApplicationLifetime lifetime)
    {
        _store = store;
        _notifier = notifier;
        _lifetime = lifetime;
    }

    public override async Task<GeneralResponse> GetGeneral(GeneralRequest request, ServerCallContext context)
    {
        DateTimeOffset? from = request.From?.ToDateTimeOffset();
        DateTimeOffset? to = request.To?.ToDateTimeOffset();
        if (from > to)
            throw new RpcException(new Status(StatusCode.InvalidArgument, "La fecha desde no puede ser posterior a la fecha hasta."));

        string? modelName = string.IsNullOrWhiteSpace(request.ModelName) ? null : request.ModelName.Trim();
        StatisticsFilter filter = new StatisticsFilter(modelName, from, to);
        GeneralStatistics? general = await ReadAsync(state =>
            modelName == null || StatisticsCalculator.ModelExists(state, modelName)
                ? StatisticsCalculator.General(state, filter)
                : null);
        if (general == null)
            throw ModelNotFound(modelName!);

        var response = new GeneralResponse
        {
            ConfirmedReservations = general.ConfirmedReservations,
            TotalSales = general.TotalSales,
            TotalRevenue = general.TotalRevenue
        };
        response.Ranking.AddRange(general.Ranking.Select(ToMessage));
        response.Sales.AddRange(general.Sales.Select(ToMessage));
        return response;
    }

    public override async Task<GrpcModelStatistics> GetModel(ModelRequest request, ServerCallContext context)
    {
        string modelName = RequiredModelName(request);
        ModelStatistics model = await ReadModelAsync(modelName) ?? throw ModelNotFound(modelName);
        return ToMessage(model);
    }

    public override async Task<ListModelsResponse> ListModels(ListModelsRequest request, ServerCallContext context)
    {
        IReadOnlyList<ModelSummary> models = await ReadAsync(StatisticsCalculator.Models);
        var response = new ListModelsResponse();
        response.Models.AddRange(models.Select(ToMessage));
        return response;
    }

    public override async Task WatchModel(ModelRequest request, IServerStreamWriter<GrpcModelStatistics> responseStream,
        ServerCallContext context)
    {
        string modelName = RequiredModelName(request);
        Channel<bool> pending = Channel.CreateBounded<bool>(new BoundedChannelOptions(1)
        {
            FullMode = BoundedChannelFullMode.DropWrite
        });
        Action<StatisticsChange> onChange = change =>
        {
            if (change.Model.ModelName == modelName)
                pending.Writer.TryWrite(true);
        };

        using CancellationTokenSource stream = CancellationTokenSource.CreateLinkedTokenSource(
            context.CancellationToken, _lifetime.ApplicationStopping);
        _notifier.Changed += onChange;
        Console.WriteLine($"Suscripción a '{modelName}' abierta. Suscripciones activas: {Interlocked.Increment(ref _activeSubscriptions)}.");
        try
        {
            ModelStatistics last = await ReadModelAsync(modelName) ?? throw ModelNotFound(modelName);
            await responseStream.WriteAsync(ToMessage(last), stream.Token);

            await foreach (bool _ in pending.Reader.ReadAllAsync(stream.Token))
            {
                ModelStatistics current = await ReadModelAsync(modelName) ?? last;
                if (current == last)
                    continue;
                await responseStream.WriteAsync(ToMessage(current), stream.Token);
                last = current;
            }
        }
        catch (OperationCanceledException) when (_lifetime.ApplicationStopping.IsCancellationRequested)
        {
            throw new RpcException(new Status(StatusCode.Unavailable, "El servidor de estadísticas se está cerrando."));
        }
        catch (OperationCanceledException) when (context.CancellationToken.IsCancellationRequested)
        {
        }
        finally
        {
            _notifier.Changed -= onChange;
            Console.WriteLine($"Suscripción a '{modelName}' cerrada. Suscripciones activas: {Interlocked.Decrement(ref _activeSubscriptions)}.");
        }
    }

    private Task<ModelStatistics?> ReadModelAsync(string modelName) =>
        ReadAsync(state => StatisticsCalculator.ModelExists(state, modelName)
            ? StatisticsCalculator.ForModel(state, modelName)
            : null);

    private async Task<T> ReadAsync<T>(Func<StatisticsState, T> query)
    {
        try
        {
            return await _store.ReadAsync(query);
        }
        catch (StatisticsStoreException ex)
        {
            throw new RpcException(new Status(StatusCode.Unavailable, ex.Message));
        }
    }

    private static string RequiredModelName(ModelRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.ModelName))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "El nombre del modelo es obligatorio."));
        return request.ModelName.Trim();
    }

    private static RpcException ModelNotFound(string modelName) =>
        new RpcException(new Status(StatusCode.NotFound, $"No hay datos del modelo '{modelName}'."));

    private static GrpcModelStatistics ToMessage(ModelStatistics model)
    {
        var message = new GrpcModelStatistics
        {
            ModelName = model.ModelName,
            ConfirmedReservations = model.ConfirmedReservations,
            Sales = model.Sales,
            Revenue = model.Revenue
        };
        if (model.IsActive.HasValue)
            message.IsActive = model.IsActive.Value;
        return message;
    }

    private static GrpcModelSummary ToMessage(ModelSummary model)
    {
        var message = new GrpcModelSummary { ModelName = model.ModelName };
        if (model.IsActive.HasValue)
            message.IsActive = model.IsActive.Value;
        return message;
    }

    private static Sale ToMessage(SaleRecord sale)
    {
        return new Sale
        {
            SaleId = sale.SaleId.ToString(),
            ReservationId = sale.ReservationId.ToString(),
            ModelName = sale.VehicleModelName,
            VehicleDescription = sale.VehicleDescription,
            BuyerUsername = sale.BuyerUsername,
            Amount = sale.Amount,
            SoldAt = Timestamp.FromDateTimeOffset(sale.SoldAt)
        };
    }
}
