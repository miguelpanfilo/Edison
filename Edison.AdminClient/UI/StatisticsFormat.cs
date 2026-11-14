using System.Globalization;
using Edison.Grpc.Statistics;

namespace Edison.AdminClient.UI;

public static class StatisticsFormat
{
    private static readonly CultureInfo Uruguay = CultureInfo.GetCultureInfo("es-UY");

    public static string Money(long amount) => $"$ {amount.ToString("N0", Uruguay)}";

    public static string Status(ModelStatistics model) =>
        !model.HasIsActive ? "Sin datos" : model.IsActive ? "Activo" : "Inactivo";
}
