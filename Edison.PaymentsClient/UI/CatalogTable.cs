namespace Edison.PaymentsClient.UI;

public static class CatalogTable
{
    public static void Print(IEnumerable<(string ModelName, int Price, int AvailableUnits)> items)
    {
        Console.WriteLine($"{"Modelo",-30} {"Precio",14} {"Disponibles",12}");
        foreach (var item in items.OrderBy(i => i.ModelName, StringComparer.OrdinalIgnoreCase))
            Console.WriteLine($"{item.ModelName,-30} {Format.Money(item.Price),14} {item.AvailableUnits,12}");
    }
}
