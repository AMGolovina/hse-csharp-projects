using System.Text;

namespace AustraliaWeather;

/// <summary>Загружает погодные наблюдения из CSV и проверяет структуру weatherAUS.</summary>
internal sealed class WeatherCsvReader
{
    private readonly string[] requiredColumns =
    [
        "Date", "Location", "MinTemp", "MaxTemp", "Rainfall", "Evaporation", "Sunshine",
        "WindGustDir", "WindGustSpeed", "WindDir9am", "WindDir3pm", "WindSpeed9am", "WindSpeed3pm",
        "Humidity9am", "Humidity3pm", "Pressure9am", "Pressure3pm", "Cloud9am", "Cloud3pm",
        "Temp9am", "Temp3pm", "RainToday", "RainTomorrow"
    ];

    /// <summary>Читает UTF-8 CSV и возвращает набор только после проверки всех записей.</summary>
    /// <param name="path">Путь к входному файлу.</param>
    /// <returns>Проверенные заголовок и наблюдения.</returns>
    /// <exception cref="FormatException">Заголовок или запись не соответствует формату.</exception>
    /// <exception cref="DecoderFallbackException">Файл содержит некорректный UTF-8.</exception>
    /// <exception cref="IOException">Входной файл отсутствует или недоступен для чтения.</exception>
    /// <exception cref="UnauthorizedAccessException">Нет доступа к файлу.</exception>
    public WeatherDataset Read(string path)
    {
        using StreamReader reader = new StreamReader(path, new UTF8Encoding(false, true));
        string[] header = CsvFields.ReadRecord(reader) ?? throw new FormatException("Входной файл пуст.");
        Dictionary<string, int> columns = GetColumnIndexes(header);
        List<WeatherRec> records = new List<WeatherRec>();
        int recordNumber = 2;

        while (true)
        {
            try
            {
                string[]? fields = CsvFields.ReadRecord(reader);
                if (fields == null)
                {
                    break;
                }

                if (fields.Length != 1 || !string.IsNullOrWhiteSpace(fields[0]))
                {
                    if (fields.Length != header.Length)
                    {
                        throw new FormatException($"Ожидалось полей: {header.Length}, получено: {fields.Length}.");
                    }

                    records.Add(new WeatherRec(fields, columns));
                }
            }
            catch (FormatException error)
            {
                throw new FormatException($"Запись {recordNumber}: {error.Message}", error);
            }

            recordNumber++;
        }

        return new WeatherDataset(header, records);
    }

    /// <summary>Проверяет набор столбцов и определяет их позиции в заголовке.</summary>
    /// <param name="header">Названия столбцов из первой записи.</param>
    /// <returns>Индексы обязательных столбцов и RISK_MM, если он присутствует.</returns>
    /// <exception cref="FormatException">Столбец отсутствует, повторяется или не предусмотрен форматом.</exception>
    private Dictionary<string, int> GetColumnIndexes(string[] header)
    {
        Dictionary<string, int> columns = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int i = 0; i < header.Length; i++)
        {
            string column = header[i].Trim();
            if ((!requiredColumns.Contains(column) && column != "RISK_MM") || !columns.TryAdd(column, i))
            {
                throw new FormatException($"Неизвестный или повторяющийся столбец: '{column}'.");
            }
        }

        string[] missing = requiredColumns.Where(column => !columns.ContainsKey(column)).ToArray();
        if (missing.Length > 0)
        {
            throw new FormatException($"Отсутствуют столбцы: {string.Join(", ", missing)}.");
        }

        return columns;
    }
}
