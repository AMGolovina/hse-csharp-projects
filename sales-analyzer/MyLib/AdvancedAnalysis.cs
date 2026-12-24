using Spectre.Console;

namespace MyLib;

/// <summary>Рассчитывает ABC, XYZ и прогноз продаж по календарным месяцам.</summary>
public static class AdvancedAnalysis
{
    public sealed record AbcResult(int ProductId, string ProductName, decimal Sales, decimal Share, string Category);
    public sealed record XyzResult(int ProductId, string ProductName, decimal AverageQuantity, decimal? Variation, string Category);
    public sealed record MonthResult(DateTime Month, decimal Sales);
    public sealed record ForecastResult(DateTime Month, decimal PredictedSales, int MonthsUsed);

    /// <summary>ABC по вкладу в рублёвый оборот; товар, пересекающий границу долей, входит в текущую группу.</summary>
    public static List<AbcResult> CalculateABC(IEnumerable<Operation> operations)
    {
        var products = operations.GroupBy(op => op.ProductId)
            .Select(group => new { Id = group.Key, Name = group.Last().ProductName, Sum = group.Sum(BaseMenuMethods.Rubles) })
            .OrderByDescending(product => product.Sum).ThenBy(product => product.Id).ToList();
        decimal total = products.Sum(product => product.Sum);
        decimal accumulated = 0;
        List<AbcResult> result = new();
        foreach (var product in products)
        {
            decimal share = total == 0 ? 0 : product.Sum / total;
            string category = product.Sum == 0 || total == 0 ? "C" :
                accumulated < total * 0.8m ? "A" : accumulated < total * 0.95m ? "B" : "C";
            result.Add(new AbcResult(product.Id, product.Name, product.Sum, share, category));
            accumulated += product.Sum;
        }

        return result;
    }

    /// <summary>XYZ учитывает количество товара во всех месяцах периода наблюдений, включая нулевой спрос.</summary>
    public static List<XyzResult> CalculateXYZ(List<Operation> operations)
    {
        DateTime[] months = CalendarMonths(operations).ToArray();
        List<XyzResult> result = new();
        foreach (var product in operations.GroupBy(op => op.ProductId))
        {
            var demand = product.GroupBy(op => MonthStart(op.OperationDate))
                .ToDictionary(group => group.Key, group => group.Sum(op => (decimal)op.Quantity));
            decimal[] quantities = months.Select(month => demand.GetValueOrDefault(month)).ToArray();
            decimal average = quantities.Average();
            decimal? variation = months.Length < 2 || average == 0 ? null :
                (decimal)Math.Sqrt(quantities.Average(value => Math.Pow((double)(value - average), 2))) / average;
            string category = variation switch
            {
                null => "Недостаточно данных",
                <= 0.1m => "X",
                <= 0.25m => "Y",
                _ => "Z"
            };

            result.Add(new XyzResult(product.Key, product.Last().ProductName, average, variation, category));
        }

        return result.OrderBy(row => row.ProductId).ToList();
    }

    /// <summary>Суммы продаж по календарным месяцам с заполнением пропущенных месяцев нулём.</summary>
    public static List<MonthResult> MonthlySales(List<Operation> operations)
    {
        var totals = operations.GroupBy(op => MonthStart(op.OperationDate))
            .ToDictionary(group => group.Key, group => group.Sum(BaseMenuMethods.Rubles));
        return CalendarMonths(operations).Select(month => new MonthResult(month, totals.GetValueOrDefault(month))).ToList();
    }

    private static DateTime MonthStart(DateTime date) => new DateTime(date.Year, date.Month, 1);

    private static IEnumerable<DateTime> CalendarMonths(List<Operation> operations)
    {
        if (operations.Count == 0) yield break;
        DateTime first = MonthStart(operations.Min(op => op.OperationDate));
        DateTime last = MonthStart(operations.Max(op => op.OperationDate));
        for (DateTime month = first; ; month = month.AddMonths(1))
        {
            yield return month;
            if (month == last) break;
        }
    }

    /// <summary>Прогноз на следующий месяц по скользящему среднему последних трёх доступных месяцев.</summary>
    public static ForecastResult? CalculateForecast(List<Operation> operations)
    {
        List<MonthResult> monthly = MonthlySales(operations);
        MonthResult[] window = monthly.TakeLast(3).ToArray();
        return window.Length == 0 ? null : new ForecastResult(window[^1].Month.AddMonths(1),
            window.Average(month => month.Sales), window.Length);
    }

    public static void ABCAnalysis(List<Operation> operations)
    {
        var results = CalculateABC(operations);
        Table table = new Table().Border(TableBorder.Rounded).Title("ABC-анализ")
            .AddColumn("ID").AddColumn("Товар").AddColumn("Продажи, RUB").AddColumn("Доля").AddColumn("Класс");
        foreach (var row in results)
        {
            table.AddRow(row.ProductId.ToString(), Markup.Escape(row.ProductName), VisualisationOperation.Money(row.Sales),
                $"{row.Share * 100:F2}%", row.Category);
        }
        AnsiConsole.Write(table);
        VisualisationOperation.DrawBars("ABC: оборот по классам, RUB", results.GroupBy(row => row.Category)
            .Select(group => (group.Key, group.Sum(row => row.Sales))));
    }

    public static void XYZAnalysis(List<Operation> operations)
    {
        var results = CalculateXYZ(operations);
        Table table = new Table().Border(TableBorder.Rounded).Title("XYZ-анализ")
            .AddColumn("ID").AddColumn("Товар").AddColumn("Среднее кол-во").AddColumn("Коэф. вариации").AddColumn("Класс");
        foreach (var row in results)
        {
            table.AddRow(row.ProductId.ToString(), Markup.Escape(row.ProductName), VisualisationOperation.Money(row.AverageQuantity),
                row.Variation is decimal variation ? $"{variation * 100:F2}%" : "—", row.Category);
        }
        AnsiConsole.Write(table);
        VisualisationOperation.DrawBars("XYZ: число товаров по классам", results.GroupBy(row => row.Category)
            .Select(group => (group.Key, (decimal)group.Count())));
    }

    public static void MovingAverageMethod(List<Operation> operations)
    {
        ForecastResult? forecast = CalculateForecast(operations);
        if (forecast == null)
        {
            Console.WriteLine("Недостаточно данных для прогноза.");
            return;
        }

        Console.WriteLine($"Прогноз на {forecast.Month:yyyy-MM}: {VisualisationOperation.Money(forecast.PredictedSales)} RUB " +
            $"(среднее за {forecast.MonthsUsed} мес.)");
    }
}
