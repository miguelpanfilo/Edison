namespace Edison.Statistics.Projections;

public record StatisticsChange(string EventType, ModelStatistics Model, GeneralStatistics General);

public class StatisticsChangeNotifier
{
    public event Action<StatisticsChange>? Changed;

    public void Notify(StatisticsChange change)
    {
        try
        {
            Changed?.Invoke(change);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Error al notificar el cambio de estadísticas de {change.Model.ModelName}: {ex.Message}");
        }
    }
}
