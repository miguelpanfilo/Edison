using Edison.Common.Models;
using Edison.Statistics.Persistence;

namespace Edison.Statistics.Projections;

public record ModelStatistics(string ModelName, bool? IsActive, int ConfirmedReservations, int Sales, long Revenue);

public record GeneralStatistics(int ConfirmedReservations, int TotalSales, long TotalRevenue, IReadOnlyList<ModelStatistics> Ranking);

public static class StatisticsCalculator
{
    public static ModelStatistics ForModel(StatisticsState state, string modelName)
    {
        HashSet<Guid> soldReservations = state.Sales.Values.Select(s => s.ReservationId).ToHashSet();
        return Calculate(state, modelName, soldReservations);
    }

    public static GeneralStatistics General(StatisticsState state)
    {
        HashSet<Guid> soldReservations = state.Sales.Values.Select(s => s.ReservationId).ToHashSet();
        List<ModelStatistics> ranking = state.Vehicles.Keys
            .Union(state.Sales.Values.Select(s => s.VehicleModelName))
            .Union(state.Reservations.Values.Select(r => r.VehicleModelName))
            .Select(model => Calculate(state, model, soldReservations))
            .OrderByDescending(m => m.Sales)
            .ThenBy(m => m.ModelName, StringComparer.Ordinal)
            .ToList();

        return new GeneralStatistics(
            ranking.Sum(m => m.ConfirmedReservations),
            state.Sales.Count,
            state.Sales.Values.Sum(s => (long)s.Amount),
            ranking);
    }

    private static ModelStatistics Calculate(StatisticsState state, string modelName, HashSet<Guid> soldReservations)
    {
        int confirmed = state.Reservations.Values.Count(r => r.VehicleModelName == modelName
            && r.State == ReservationState.Confirmed && !soldReservations.Contains(r.ReservationId));
        List<SaleRecord> sales = state.Sales.Values.Where(s => s.VehicleModelName == modelName).ToList();
        bool? isActive = state.Vehicles.TryGetValue(modelName, out VehicleRecord? vehicle) ? vehicle.IsActive : null;
        return new ModelStatistics(modelName, isActive, confirmed, sales.Count, sales.Sum(s => (long)s.Amount));
    }
}
