namespace MyLib;

/// <summary>Подготовленные, безопасные для HTML данные шаблона отчёта.</summary>
public class SalesReportModel
{
    public sealed record TableSection(string Title, string[] Headers, string[][] Rows);
    public sealed record ChartBar(string Label, string Value, string Width);
    public sealed record ChartSection(string Title, ChartBar[] Bars);

    public string Period { get; set; } = "";
    public string Count { get; set; } = "";
    public string Revenue { get; set; } = "";
    public string Average { get; set; } = "";
    public string Forecast { get; set; } = "";
    public List<TableSection> Tables { get; } = new();
    public List<ChartSection> Charts { get; } = new();
}
