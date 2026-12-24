namespace AustraliaWeather;

/// <summary>Хранит загруженный набор и создаёт выборки, сохраняя исходный заголовок CSV.</summary>
internal sealed class WeatherDataset
{
    public IReadOnlyList<string> Header { get; }
    public IReadOnlyList<WeatherRec> Records { get; }

    /// <summary>Сохраняет копии заголовка и списка загруженных наблюдений.</summary>
    /// <param name="header">Названия столбцов в порядке исходного файла.</param>
    /// <param name="records">Наблюдения в порядке исходного файла.</param>
    public WeatherDataset(string[] header, IEnumerable<WeatherRec> records)
    {
        Header = Array.AsReadOnly((string[])header.Clone());
        Records = Array.AsReadOnly(records.ToArray());
    }

    /// <summary>Выбирает все записи Сиднея за 2009 и 2010 годы.</summary>
    /// <returns>Подходящие записи в порядке исходного файла.</returns>
    public IEnumerable<WeatherRec> SydneyRecords()
    {
        return Records.Where(record => record.Location == "Sydney" && record.Date.Year is 2009 or 2010);
    }

    /// <summary>Выбирает дни с не менее чем четырьмя часами солнечной погоды.</summary>
    /// <returns>Подходящие записи в порядке исходного файла.</returns>
    public IEnumerable<WeatherRec> SunnyRecords()
    {
        return Records.Where(record => record.Sunshine >= 4);
    }

    /// <summary>Группирует наблюдения по станции в порядке первого появления станций.</summary>
    /// <returns>Группы с сохранением исходного порядка записей.</returns>
    public IEnumerable<IGrouping<string, WeatherRec>> Locations()
    {
        return Records.GroupBy(record => record.Location);
    }

    /// <summary>Переупорядочивает записи каждой станции по убыванию осадков.</summary>
    /// <returns>Группы в исходном порядке. Записи без измерений осадков идут в конце группы.</returns>
    public IEnumerable<(string Location, IOrderedEnumerable<WeatherRec> Records)> RainfallByLocation()
    {
        return Locations().Select(group =>
            (group.Key, group.OrderByDescending(record => record.Rainfall)));
    }

    /// <summary>Подсчитывает наблюдения с ветром слабее 13 км/ч.</summary>
    /// <param name="filterDirection">Учитывать только направления W, WSW, SW, SSW и S.</param>
    /// <returns>Число подходящих наблюдений.</returns>
    public int FishingDayCount(bool filterDirection)
    {
        return Records.Count(record => record.WindSpeed3pm < 13 &&
            (!filterDirection || record.WindDir3pm is "W" or "WSW" or "SW" or "SSW" or "S"));
    }

    /// <summary>Подсчитывает наблюдения с дождём и максимальной температурой от 20°C.</summary>
    /// <returns>Число тёплых дождливых наблюдений.</returns>
    public int WarmRainyDayCount()
    {
        return Records.Count(record => record.MaxTemp >= 20 && record.RainToday);
    }

    /// <summary>Подсчитывает наблюдения с утренним давлением от 1000 до 1007 включительно.</summary>
    /// <returns>Число наблюдений в заданном диапазоне.</returns>
    public int NormalPressureDayCount()
    {
        return Records.Count(record => record.Pressure9am is >= 1000 and <= 1007);
    }
}
