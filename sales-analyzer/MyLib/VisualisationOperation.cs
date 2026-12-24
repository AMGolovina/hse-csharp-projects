using Spectre.Console;
using System.Globalization;

namespace MyLib;

/// <summary>Отображает транзакции, диаграммы и интерактивную таблицу Spectre.Console.</summary>
public static class VisualisationOperation
{
    public static string Money(decimal amount) => amount.ToString("F2", CultureInfo.InvariantCulture);

    public static string Amount(decimal? amount) => amount is decimal value ? Money(value) : "Нет курса";

    public static string Rate(decimal? rate) => rate is decimal value
        ? value.ToString("0.##########", CultureInfo.InvariantCulture) : "Нет курса";

    /// <summary>Отображает каждое поле продажи, используя компактную таблицу на узком экране.</summary>
    public static void ShowOperations(IEnumerable<Operation> operations)
    {
        bool compact = AnsiConsole.Profile.Width < 150;
        Table table = new Table().Border(TableBorder.Rounded);
        string[] columns = compact
            ? new[] { "ID", "Дата", "Товар / категория", "Кол-во", "Цена / сумма", "Регион" }
            : new[] { "ID", "Дата", "ID товара", "Категория", "Товар", "Кол-во",
                "Цена", "Сумма", "Валюта", "Курс", "Сумма, RUB", "Регион" };
        foreach (string column in columns)
        {
            table.AddColumn(column);
        }

        foreach (Operation op in operations)
        {
            if (compact)
            {
                string product = $"{op.ProductName}\nID: {op.ProductId}\nКат.: {op.ProductCategory}";
                string value = $"Цена: {Money(op.PricePerUnit)} {op.Currency}\n" +
                    $"Итого: {Money(op.Price)} {op.Currency}\nКурс: {Rate(op.ExchangeRate)}\nRUB: {Amount(op.PriceRUB)}";
                table.AddRow(op.OperationId.ToString(), op.OperationDate.ToString("yyyy-MM-dd"),
                    Markup.Escape(product), op.Quantity.ToString(), value, Markup.Escape(op.Region));
            }
            else
            {
                table.AddRow(op.OperationId.ToString(), op.OperationDate.ToString("yyyy-MM-dd"), op.ProductId.ToString(),
                    Markup.Escape(op.ProductCategory), Markup.Escape(op.ProductName), op.Quantity.ToString(),
                    Money(op.PricePerUnit), Money(op.Price), op.Currency, Rate(op.ExchangeRate),
                    Amount(op.PriceRUB), Markup.Escape(op.Region));
            }
        }

        AnsiConsole.Write(table);
    }

    /// <summary>Позволяет листать страницы, добавлять и удалять шаги фильтрации и сортировки прямо в таблице.</summary>
    public static void Browse(List<Operation> operations)
    {
        const int pageSize = 8;
        int page = 0;
        OperationView view = new OperationView();
        while (true)
        {
            List<Operation> filtered = view.Apply(operations);
            int pages = Math.Max(1, (filtered.Count + pageSize - 1) / pageSize);
            page = Math.Min(page, pages - 1);
            // В интерактивном терминале перерисовываем текущую таблицу.
            if (!Console.IsOutputRedirected) AnsiConsole.Clear();

            Console.WriteLine($"Страница {page + 1}/{pages} · Записей: {filtered.Count}/{operations.Count}");
            ShowOperations(filtered.Skip(page * pageSize).Take(pageSize));
            string[] rules = view.Descriptions;
            for (int i = 0; i < rules.Length; i++)
            {
                Console.WriteLine($"{i + 1}. {rules[i]}");
            }

            string command = ConsoleInput.Choice(
                "n — дальше, p — назад, f — фильтр, s — сортировка, r — убрать шаг, c — сброс, q — выход:",
                "n", "p", "f", "s", "r", "c", "q");
            switch (command)
            {
                case "n": page = Math.Min(page + 1, pages - 1); break;
                case "p": page = Math.Max(page - 1, 0); break;
                case "f": AddFilter(view); page = 0; break;
                case "s": AddSort(view); page = 0; break;
                case "r":
                    if (rules.Length > 0)
                    {
                        int number;
                        do
                        {
                            number = ConsoleInput.Integer("Номер удаляемого шага");
                            if (number > rules.Length) Console.WriteLine("Такого шага нет.");
                        } while (number > rules.Length);
                        view.RemoveAt(number - 1);
                    }
                    page = 0;
                    break;
                case "c": view.Clear(); page = 0; break;
                case "q": return;
            }
        }
    }

    private static void AddFilter(OperationView view)
    {
        Console.WriteLine("1. Дата  2. ID товара  3. Название  4. Регион  5. Категория  6. Валюта");
        switch (ConsoleInput.Choice("Поле фильтра:", "1", "2", "3", "4", "5", "6"))
        {
            case "1":
                var (start, end) = ConsoleInput.DateRange();
                view.AddFilter($"Дата {start:yyyy-MM-dd} — {end:yyyy-MM-dd}",
                    op => op.OperationDate.Date >= start && op.OperationDate.Date <= end);
                break;
            case "2":
                int product = ConsoleInput.Integer("ID товара");
                view.AddFilter($"ID товара = {product}", op => op.ProductId == product);
                break;
            case "3":
                string name = ConsoleInput.Text("Часть названия");
                view.AddFilter($"Название содержит {name}", op => op.ProductName.Contains(name, StringComparison.OrdinalIgnoreCase));
                break;
            case "4":
                string region = ConsoleInput.Text("Регион");
                view.AddFilter($"Регион = {region}", op => op.Region.Equals(region, StringComparison.OrdinalIgnoreCase));
                break;
            case "5":
                string category = ConsoleInput.Text("Категория");
                view.AddFilter($"Категория = {category}", op => op.ProductCategory.Equals(category, StringComparison.OrdinalIgnoreCase));
                break;
            case "6":
                string currency = ConsoleInput.Currency("Валюта");
                view.AddFilter($"Валюта = {currency}", op => op.Currency == currency);
                break;
        }
    }

    private static void AddSort(OperationView view)
    {
        Console.WriteLine("1. Дата  2. ID транзакции  3. Сумма в RUB  4. Название  5. Регион");
        string field = ConsoleInput.Choice("Поле сортировки:", "1", "2", "3", "4", "5");
        bool ascending = ConsoleInput.Choice("1. По возрастанию  2. По убыванию:", "1", "2") == "1";
        string[] fields = { "Дата", "ID транзакции", "Сумма в RUB", "Название", "Регион" };
        string description = "Сортировка: " + fields[int.Parse(field) - 1] + (ascending ? " ↑" : " ↓");
        view.AddSort(description, source => field switch
        {
            "1" => Order(source, op => op.OperationDate, ascending),
            "2" => Order(source, op => op.OperationId, ascending),
            "3" => ascending
                ? source.OrderBy(op => op.PriceRUB == null).ThenBy(op => op.PriceRUB)
                : source.OrderBy(op => op.PriceRUB == null).ThenByDescending(op => op.PriceRUB),
            "4" => Order(source, op => op.ProductName, ascending),
            _ => Order(source, op => op.Region, ascending)
        });
    }

    private static IEnumerable<Operation> Order<T>(IEnumerable<Operation> source, Func<Operation, T> selector, bool ascending)
    {
        return ascending ? source.OrderBy(selector) : source.OrderByDescending(selector);
    }

    public static IEnumerable<Operation> InPeriod(IEnumerable<Operation> operations, DateTime start, DateTime end)
    {
        return operations.Where(op => op.OperationDate.Date >= start.Date && op.OperationDate.Date <= end.Date);
    }

    public static void DisplayBarChart(List<Operation> operations)
    {
        var (start, end) = ConsoleInput.DateRange();
        var sales = InPeriod(operations, start, end).GroupBy(op => op.OperationDate.Date)
            .OrderBy(group => group.Key).Select(group => (group.Key.ToString("yyyy-MM-dd"),
                group.Sum(BaseMenuMethods.Rubles))).ToList();
        DrawBars("Продажи по дням, RUB", sales);
    }

    public static void DisplayBreakdownChart(List<Operation> operations)
    {
        var (start, end) = ConsoleInput.DateRange();
        var categories = InPeriod(operations, start, end).GroupBy(op => op.ProductCategory)
            .Select(group => (group.Key, group.Sum(BaseMenuMethods.Rubles)))
            .Where(item => item.Item2 > 0).ToList();
        if (categories.Count == 0)
        {
            Console.WriteLine("Нет положительных сумм за выбранный период.");
            return;
        }

        Color[] colors = { Color.Blue, Color.Green, Color.Orange1, Color.Purple, Color.Yellow, Color.Teal };
        BreakdownChart chart = new BreakdownChart().Width(60).FullSize();
        for (int i = 0; i < categories.Count; i++)
        {
            chart.AddItem(Markup.Escape(categories[i].Key), (double)categories[i].Item2, colors[i % colors.Length]);
        }
        Console.WriteLine("Распределение продаж по категориям, RUB");
        AnsiConsole.Write(chart);
    }

    /// <summary>Показывает горизонтальную гистограмму на основе положительных сумм.</summary>
    public static void DrawBars(string title, IEnumerable<(string Label, decimal Value)> values)
    {
        var bars = values.ToList();
        if (bars.Count == 0 || bars.All(bar => bar.Value == 0))
        {
            Console.WriteLine("Нет положительных значений для диаграммы.");
            return;
        }

        BarChart chart = new BarChart().Width(60).Label(title).CenterLabel();
        foreach (var bar in bars)
        {
            chart.AddItem(Markup.Escape(bar.Label), (double)bar.Value, Color.Purple);
        }

        AnsiConsole.Write(chart);
    }
}
