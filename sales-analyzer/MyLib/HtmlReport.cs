using RazorEngineCore;
using System.Globalization;
using System.Net;

namespace MyLib;

/// <summary>Формирует HTML-отчёт из подготовленных показателей и шаблона RazorEngineCore.</summary>
public static class HtmlReport
{
    private static readonly Lazy<IRazorEngineCompiledTemplate<RazorEngineTemplateBase<SalesReportModel>>> Template
        = new Lazy<IRazorEngineCompiledTemplate<RazorEngineTemplateBase<SalesReportModel>>>(CompileTemplate);

    public static void Generate(string path, List<Operation> operations)
    {
        SalesReportModel model = BuildModel(operations);
        string html = Template.Value.Run(instance => instance.Model = model);
        BaseMenuMethods.WriteFile(path, html);
    }

    private static IRazorEngineCompiledTemplate<RazorEngineTemplateBase<SalesReportModel>> CompileTemplate()
    {
        using Stream stream = typeof(HtmlReport).Assembly.GetManifestResourceStream("MyLib.Templates.SalesReport.cshtml")
            ?? throw new InvalidOperationException("Не найден встроенный шаблон отчёта.");
        using StreamReader reader = new StreamReader(stream);
        IRazorEngine engine = new RazorEngine();
        return engine.Compile<RazorEngineTemplateBase<SalesReportModel>>(reader.ReadToEnd(),
            builder =>
            {
                builder.AddAssemblyReference(typeof(SalesReportModel));
                builder.AddAssemblyReferenceByName("System.Collections");
            });
    }

    /// <summary>Использует те же методы расчёта, что и консольные таблицы.</summary>
    private static SalesReportModel BuildModel(List<Operation> operations)
    {
        decimal total = operations.Sum(BaseMenuMethods.Rubles);
        var abc = AdvancedAnalysis.CalculateABC(operations);
        var xyz = AdvancedAnalysis.CalculateXYZ(operations);
        var months = AdvancedAnalysis.MonthlySales(operations);
        var regions = AnalyticsByRegion.Calculate(operations);
        var forecast = AdvancedAnalysis.CalculateForecast(operations);

        SalesReportModel model = new SalesReportModel
        {
            Period = operations.Count == 0 ? "Нет данных" :
                $"{operations.Min(op => op.OperationDate):yyyy-MM-dd} — {operations.Max(op => op.OperationDate):yyyy-MM-dd}",
            Count = operations.Count.ToString(CultureInfo.InvariantCulture),
            Revenue = Money(total) + " RUB",
            Average = Money(operations.Count == 0 ? 0 : total / operations.Count) + " RUB",
            Forecast = forecast == null ? "Недостаточно данных" :
                $"{forecast.Month:yyyy-MM} · {Money(forecast.PredictedSales)} RUB ({forecast.MonthsUsed} мес.)"
        };

        model.Charts.Add(Chart("Продажи по месяцам, RUB", months.Select(row => (row.Month.ToString("yyyy-MM"), row.Sales))));
        model.Charts.Add(Chart("Продажи по категориям, RUB", operations.GroupBy(op => op.ProductCategory)
            .Select(group => (group.Key, group.Sum(BaseMenuMethods.Rubles)))));
        model.Charts.Add(Chart("ABC: продажи по классам, RUB", abc.GroupBy(row => row.Category)
            .Select(group => (group.Key, group.Sum(row => row.Sales)))));
        model.Charts.Add(Chart("XYZ: товары по классам", xyz.GroupBy(row => row.Category)
            .Select(group => (group.Key, (decimal)group.Count()))));

        model.Tables.Add(Table("Регионы", new[] { "Регион", "Транзакций", "Продажи, RUB" },
            regions.Select(row => new[] { row.Region, row.TransactionCount.ToString(), Money(row.TotalSales) })));
        model.Tables.Add(Table("ABC-анализ", new[] { "ID товара", "Товар", "Продажи, RUB", "Доля", "Класс" },
            abc.Select(row => new[] { row.ProductId.ToString(), row.ProductName, Money(row.Sales),
                Money(row.Share * 100) + "%", row.Category })));
        model.Tables.Add(Table("XYZ-анализ", new[] { "ID товара", "Товар", "Среднее количество", "Вариация", "Класс" },
            xyz.Select(row => new[] { row.ProductId.ToString(), row.ProductName, Money(row.AverageQuantity),
                row.Variation is decimal variation ? Money(variation * 100) + "%" : "—", row.Category })));
        model.Tables.Add(Table("Транзакции", new[] { "ID", "Дата", "ID товара", "Товар", "Категория", "Количество",
                    "Цена за ед.", "Валюта", "Сумма", "Курс", "Сумма, RUB", "Регион" },
            operations.Select(op => new[] { op.OperationId.ToString(), op.OperationDate.ToString("yyyy-MM-dd"),
                op.ProductId.ToString(), op.ProductName, op.ProductCategory, op.Quantity.ToString(), Money(op.PricePerUnit),
                op.Currency, Money(op.Price), VisualisationOperation.Rate(op.ExchangeRate), Money(BaseMenuMethods.Rubles(op)), op.Region })));

        return model;
    }

    private static SalesReportModel.TableSection Table(string title, string[] headers, IEnumerable<string[]> rows)
    {
        // RazorEngineCore не кодирует значения автоматически.
        return new SalesReportModel.TableSection(WebUtility.HtmlEncode(title),
            headers.Select(header => WebUtility.HtmlEncode(header)).ToArray(),
            rows.Select(row => row.Select(cell => WebUtility.HtmlEncode(cell)).ToArray()).ToArray());
    }

    private static SalesReportModel.ChartSection Chart(string title, IEnumerable<(string Label, decimal Value)> values)
    {
        var items = values.ToArray();
        decimal maximum = items.Select(item => item.Value).DefaultIfEmpty(0).Max();
        return new SalesReportModel.ChartSection(WebUtility.HtmlEncode(title),
            items.Select(item => new SalesReportModel.ChartBar(WebUtility.HtmlEncode(item.Label),
                Money(item.Value), (maximum == 0 ? 0 : item.Value / maximum * 100)
                    .ToString("0.##", CultureInfo.InvariantCulture))).ToArray());
    }

    private static string Money(decimal amount) => VisualisationOperation.Money(amount);
}
