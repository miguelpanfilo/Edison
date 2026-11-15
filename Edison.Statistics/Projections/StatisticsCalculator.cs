using Edison.Common.Models;
using Edison.Statistics.Persistence;

namespace Edison.Statistics.Projections;

public record ModelStatistics(string ModelName, bool? IsActive, int ConfirmedReservations, int Sales, long Revenue);

public record ModelSummary(string ModelName, bool? IsActive);

public record GeneralStatistics(int ConfirmedReservations, int TotalSales, long TotalRevenue,
    IReadOnlyList<ModelStatistics> Ranking, IReadOnlyList<SaleRecord> Sales);

public record StatisticsFilter(string? ModelName, DateTimeOffset? From, DateTimeOffset? To)
{
    public static readonly StatisticsFilter None = new(null, null, null);

    public bool Includes(SaleRecord sale) =>
        (From == null || sale.SoldAt >= From) && (To == null || sale.SoldAt <= To);
}

public static class StatisticsCalculator
{
    public static bool ModelExists(StatisticsState state, string modelName) =>
        state.Vehicles.ContainsKey(modelName)
        || state.Sales.Values.Any(s => s.VehicleModelName == modelName)
        || state.Reservations.Values.Any(r => r.VehicleModelName == modelName);

    public static ModelStatistics ForModel(StatisticsState state, string modelName) =>
        Calculate(state, modelName, StatisticsFilter.None, SoldReservations(state));

    public static GeneralStatistics General(StatisticsState state) => General(state, StatisticsFilter.None);

    public static GeneralStatistics General(StatisticsState state, StatisticsFilter filter)
    {
        HashSet<Guid> soldReservations = SoldReservations(state);
        IEnumerable<string> models = filter.ModelName != null
            ? new[] { filter.ModelName }
            : ModelNames(state);

        List<ModelStatistics> ranking = models
            .Select(model => Calculate(state, model, filter, soldReservations))
            .OrderByDescending(m => m.Sales)
            .ThenBy(m => m.ModelName, StringComparer.Ordinal)
            .ToList();

        List<SaleRecord> sales = state.Sales.Values
            .Where(s => (filter.ModelName == null || s.VehicleModelName == filter.ModelName) && filter.Includes(s))
            .OrderBy(s => s.SoldAt)
            .ThenBy(s => s.SaleId)
            .ToList();

        return new GeneralStatistics(
            ranking.Sum(m => m.ConfirmedReservations),
            sales.Count,
            sales.Sum(s => (long)s.Amount),
            ranking,
            sales);
    }

    public static IReadOnlyList<ModelSummary> Models(StatisticsState state) =>
        ModelNames(state)
            .OrderBy(name => name, StringComparer.Ordinal)
            .Select(name => new ModelSummary(name, IsActive(state, name)))
            .ToList();

    private static IEnumerable<string> ModelNames(StatisticsState state) =>
        state.Vehicles.Keys
            .Union(state.Sales.Values.Select(s => s.VehicleModelName))
            .Union(state.Reservations.Values.Select(r => r.VehicleModelName));

    private static bool? IsActive(StatisticsState state, string modelName) =>
        state.Vehicles.TryGetValue(modelName, out VehicleRecord? vehicle) ? vehicle.IsActive : null;

    private static HashSet<Guid> SoldReservations(StatisticsState state) =>
        state.Sales.Values.Select(s => s.ReservationId).ToHashSet();

    private static ModelStatistics Calculate(StatisticsState state, string modelName, StatisticsFilter filter,
        HashSet<Guid> soldReservations)
    {
        int confirmed = state.Reservations.Values.Count(r => r.VehicleModelName == modelName
            && r.State == ReservationState.Confirmed && !soldReservations.Contains(r.ReservationId));
        List<SaleRecord> sales = state.Sales.Values.Where(s => s.VehicleModelName == modelName && filter.Includes(s)).ToList();
        return new ModelStatistics(modelName, IsActive(state, modelName), confirmed, sales.Count, sales.Sum(s => (long)s.Amount));
    }
}
