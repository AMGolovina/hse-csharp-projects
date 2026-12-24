using System.Globalization;

namespace MyLib;

/// <summary>Проверяет данные, которые пользователь вводит в меню.</summary>
public static class ConsoleInput
{
    public static string Line(string prompt)
    {
        Console.Write(prompt);
        return Console.ReadLine()?.Trim() ?? throw new OperationCanceledException("Ввод завершён.");
    }

    public static string Text(string prompt, string? current = null)
    {
        while (true)
        {
            string text = Line(prompt + (current == null ? ": " : $" [{current}]: "));
            if (text.Length != 0) return text;
            if (current != null) return current;
            Console.WriteLine("Значение не может быть пустым.");
        }
    }

    public static int Integer(string prompt, int minimum = 1, int? current = null)
    {
        while (true)
        {
            string text = Line(prompt + (current == null ? ": " : $" [{current}]: "));
            if (text.Length == 0 && current.HasValue) return current.Value;
            if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int result) && result >= minimum)
            {
                return result;
            }

            Console.WriteLine($"Введите целое число не меньше {minimum}.");
        }
    }

    public static decimal Money(string prompt, decimal? current = null)
    {
        while (true)
        {
            string text = Line(prompt + (current == null ? ": " : $" [{current.Value.ToString(CultureInfo.InvariantCulture)}]: "));
            if (text.Length == 0 && current.HasValue) return current.Value;
            if (decimal.TryParse(text.Replace(',', '.'), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
                    CultureInfo.InvariantCulture, out decimal value) && value >= 0)
            {
                return value;
            }

            Console.WriteLine("Введите неотрицательное число.");
        }
    }

    public static DateTime Date(string prompt, DateTime? current = null)
    {
        while (true)
        {
            string text = Line(prompt + (current == null ? " (гггг-мм-дд): " : $" [{current:yyyy-MM-dd}]: "));
            if (text.Length == 0 && current.HasValue) return current.Value;
            if (DateTime.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date))
            {
                return date;
            }

            Console.WriteLine("Введите дату в формате гггг-мм-дд.");
        }
    }

    public static (DateTime Start, DateTime End) DateRange()
    {
        while (true)
        {
            DateTime start = Date("Начальная дата");
            DateTime end = Date("Конечная дата");
            if (start <= end) return (start, end);
            Console.WriteLine("Начальная дата должна быть не позже конечной.");
        }
    }

    public static string Choice(string prompt, params string[] choices)
    {
        while (true)
        {
            string value = Line(prompt + " ").ToLowerInvariant();
            if (choices.Contains(value)) return value;
            Console.WriteLine("Некорректный выбор. Попробуйте снова.");
        }
    }

    public static string Currency(string prompt, string? current = null)
    {
        while (true)
        {
            string currency = Text(prompt, current);
            try { return Integrtion.NormalizeCurrency(currency); }
            catch (FormatException error) { Console.WriteLine(error.Message); }
        }
    }

    /// <summary>Запрашивает название файла и подтверждение, если файл уже существует.</summary>
    public static string? ConfirmOutputPath(string prompt, string? defaultPath = null)
    {
        string path = Text(prompt, defaultPath);
        path = Path.GetFullPath(path.Trim('"'));
        if (File.Exists(path) && Choice("Файл существует. Перезаписать? (да/нет):", "да", "нет") != "да")
        {
            return null;
        }

        return path;
    }
}
