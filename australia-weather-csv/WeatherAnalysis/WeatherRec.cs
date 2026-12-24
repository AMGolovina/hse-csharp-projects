using System.Globalization;

namespace AustraliaWeather;

/// <summary>Хранит одно наблюдение, исходные поля CSV и значения для расчётов.</summary>
internal sealed class WeatherRec
{
    public DateOnly Date { get; }
    public string Location { get; }
    public double? MaxTemp { get; }
    public double? Rainfall { get; }
    public double? Sunshine { get; }
    public string WindDir3pm { get; }
    public double? WindSpeed3pm { get; }
    public double? Pressure9am { get; }
    public bool RainToday { get; }
    public IReadOnlyList<string> Fields { get; }

    /// <summary>Проверяет поля наблюдения и сохраняет их в исходном порядке.</summary>
    /// <param name="fields">Поля, полученные при чтении строки. Собственная копия хранится внутри объекта.</param>
    /// <param name="columns">Индексы столбцов проверенного заголовка.</param>
    /// <exception cref="FormatException">Неверная дата, отсутствующая локация или некорректное значение в поле.</exception>
    public WeatherRec(string[] fields, IReadOnlyDictionary<string, int> columns)
    {
        if (!DateOnly.TryParseExact(fields[columns["Date"]].Trim(), "yyyy-MM-dd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date))
        {
            throw new FormatException("Поле Date должно содержать дату в формате ГГГГ-ММ-ДД.");
        }

        Date = date;
        Location = fields[columns["Location"]].Trim();
        if (IsMissing(Location))
        {
            throw new FormatException("Поле Location не заполнено.");
        }

        MaxTemp = ReadNumber(fields[columns["MaxTemp"]], "MaxTemp");
        Rainfall = ReadNumber(fields[columns["Rainfall"]], "Rainfall");
        Sunshine = ReadNumber(fields[columns["Sunshine"]], "Sunshine");
        WindDir3pm = fields[columns["WindDir3pm"]].Trim();
        WindSpeed3pm = ReadNumber(fields[columns["WindSpeed3pm"]], "WindSpeed3pm");
        Pressure9am = ReadNumber(fields[columns["Pressure9am"]], "Pressure9am");

        string rain = fields[columns["RainToday"]].Trim();
        string tomorrow = fields[columns["RainTomorrow"]].Trim();
        RainToday = ReadRainFlag(rain, "RainToday");
        ReadRainFlag(tomorrow, "RainTomorrow");

        foreach (string column in new[] { "MinTemp", "Evaporation", "WindGustSpeed", "WindSpeed9am",
                     "Humidity9am", "Humidity3pm", "Pressure3pm", "Cloud9am", "Cloud3pm", "Temp9am", "Temp3pm" })
        {
            ReadNumber(fields[columns[column]], column);
        }

        if (columns.TryGetValue("RISK_MM", out int riskIndex))
        {
            ReadNumber(fields[riskIndex], "RISK_MM");
        }

        Fields = Array.AsReadOnly((string[])fields.Clone());
    }

    /// <summary>Проверяет допустимые текстовые значения признака дождя.</summary>
    /// <param name="value">Значение поля без внешних пробелов.</param>
    /// <param name="column">Имя столбца для диагностики.</param>
    /// <returns>True для Yes, false для No и пропуска.</returns>
    /// <exception cref="FormatException">Указано неизвестное значение.</exception>
    private static bool ReadRainFlag(string value, string column)
    {
        if (value == "Yes")
        {
            return true;
        }

        if (value == "No" || IsMissing(value))
        {
            return false;
        }

        throw new FormatException($"Поле {column} должно содержать Yes, No или пропуск.");
    }

    /// <summary>Преобразует значение числового столбца с десятичной точкой.</summary>
    /// <param name="value">Исходное текстовое значение.</param>
    /// <param name="column">Имя столбца для диагностики.</param>
    /// <returns>Число или null для пропуска.</returns>
    /// <exception cref="FormatException">Поле заполнено, но конечное число не распознано.</exception>
    private static double? ReadNumber(string value, string column)
    {
        value = value.Trim();
        if (IsMissing(value))
        {
            return null;
        }

        if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double result) &&
            double.IsFinite(result))
        {
            return result;
        }

        throw new FormatException($"Поле {column} должно содержать число или пропуск.");
    }

    /// <summary>Определяет, отсутствует ли значение в поле.</summary>
    /// <param name="value">Значение без внешних пробелов.</param>
    /// <returns>True для пустого поля, NA и NaN.</returns>
    private static bool IsMissing(string value)
    {
        return value.Length == 0 || value.Equals("NA", StringComparison.OrdinalIgnoreCase) ||
            value.Equals("NaN", StringComparison.OrdinalIgnoreCase);
    }
}
