using System.Globalization;

namespace AustraliaWeather;

/// <summary>Показывает в консоли записи и результаты расчётов.</summary>
internal sealed class WeatherConsoleView
{
    /// <summary>Выводит статистику по ветру, температуре, дождю, давлению и локациям.</summary>
    /// <param name="dataset">Загруженный набор наблюдений.</param>
    public void ShowSummary(WeatherDataset dataset)
    {
        Console.WriteLine($"Дней для рыбалки (ветер < 13 км/ч): {dataset.FishingDayCount(false)}");
        Console.WriteLine($"Из них с направлениями W, WSW, SW, SSW, S: {dataset.FishingDayCount(true)}");
        Console.WriteLine($"Тёплых дождливых дней: {dataset.WarmRainyDayCount()}");
        Console.WriteLine($"Дней с утренним давлением 1000–1007 гПа: {dataset.NormalPressureDayCount()}");

        IGrouping<string, WeatherRec>[] groups = dataset.Locations().ToArray();
        Console.WriteLine($"Локаций: {groups.Length}");
        foreach (IGrouping<string, WeatherRec> group in groups)
        {
            Console.WriteLine($"  {group.Key}: {group.Count()}");
        }
    }

    /// <summary>Выводит заголовок и все записи выборки.</summary>
    /// <param name="header">Заголовок CSV.</param>
    /// <param name="records">Записи для вывода в нужном порядке.</param>
    public void ShowRecords(IReadOnlyList<string> header, IEnumerable<WeatherRec> records)
    {
        Console.WriteLine(CsvFields.FormatRecord(header));
        int count = 0;
        foreach (WeatherRec record in records)
        {
            Console.WriteLine(CsvFields.FormatRecord(record.Fields));
            count++;
        }

        Console.WriteLine($"Записей: {count}");
    }

    /// <summary>Показывает самый солнечный день перед списком солнечных наблюдений.</summary>
    /// <param name="dataset">Загруженный набор наблюдений.</param>
    public void ShowSunnyDays(WeatherDataset dataset)
    {
        WeatherRec[] records = dataset.SunnyRecords().ToArray();
        WeatherRec? longest = records.MaxBy(record => record.Sunshine);
        if (longest != null)
        {
            Console.WriteLine($"Самый солнечный день: {longest.Date:yyyy-MM-dd}. " +
                $"Максимальная температура: {FormatMeasurement(longest.MaxTemp, "°C")}.");
        }
        else
        {
            Console.WriteLine("Дней с четырьмя часами солнца и больше нет.");
        }

        ShowRecords(dataset.Header, records);
    }

    /// <summary>Выводит группы по локациям. Перед каждой группой показывает средние осадки.</summary>
    /// <param name="dataset">Загруженный набор наблюдений.</param>
    public void ShowRainfall(WeatherDataset dataset)
    {
        if (dataset.Records.Count == 0)
        {
            Console.WriteLine("Наблюдений для группировки нет.");
        }

        foreach (var group in dataset.RainfallByLocation())
        {
            WeatherRec[] records = group.Records.ToArray();
            double? average = records.Average(record => record.Rainfall);
            Console.WriteLine($"{group.Location}. Средние осадки: {FormatMeasurement(average, "мм")}.");
            ShowRecords(dataset.Header, records);
        }
    }

    /// <summary>Форматирует измерение для вывода или обозначает пропуск.</summary>
    /// <param name="value">Измерение или null при отсутствии данных.</param>
    /// <param name="unit">Единица измерения.</param>
    /// <returns>Текст для консоли.</returns>
    private string FormatMeasurement(double? value, string unit)
    {
        return value is double number
            ? $"{number.ToString("0.##", CultureInfo.InvariantCulture)} {unit}"
            : "нет данных";
    }
}
