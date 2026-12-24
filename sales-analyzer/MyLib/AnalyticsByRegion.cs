using Spectre.Console;

namespace MyLib;

/// <summary>Вычисляет аналитику по регионам в единой валюте.</summary>
public static class AnalyticsByRegion
{
    public sealed record RegionResult(string Region, int TransactionCount, decimal TotalSales);

    public static List<RegionResult> Calculate(IEnumerable<Operation> operations)
    {
        return operations.GroupBy(op => op.Region, StringComparer.OrdinalIgnoreCase)
            .Select(group => new RegionResult(group.Key, group.Count(), group.Sum(BaseMenuMethods.Rubles))).ToList();
    }

    /// <summary>Показывает суммы, число транзакций и позволяет сортировать по имени, сумме и количеству.</summary>
    public static void DisplayByRegionTabel(List<Operation> operations)
    {
        List<RegionResult> data = Calculate(operations);
        Console.WriteLine("1. Регион А–Я  2. Регион Я–А  3. Сумма ↑  4. Сумма ↓  5. Количество ↑  6. Количество ↓  7. Без сортировки");
        IEnumerable<RegionResult> sorted = ConsoleInput.Choice("Сортировка регионов:", "1", "2", "3", "4", "5", "6", "7") switch
        {
            "1" => data.OrderBy(row => row.Region),
            "2" => data.OrderByDescending(row => row.Region),
            "3" => data.OrderBy(row => row.TotalSales),
            "4" => data.OrderByDescending(row => row.TotalSales),
            "5" => data.OrderBy(row => row.TransactionCount),
            "6" => data.OrderByDescending(row => row.TransactionCount),
            _ => data
        };

        Table table = new Table().Border(TableBorder.Rounded).Title("Аналитика по регионам")
            .AddColumn("Регион").AddColumn("Сумма продаж, RUB").AddColumn("Транзакций");
        foreach (RegionResult row in sorted)
        {
            table.AddRow(Markup.Escape(row.Region), VisualisationOperation.Money(row.TotalSales), row.TransactionCount.ToString());
        }

        AnsiConsole.Write(table);
    }
}
