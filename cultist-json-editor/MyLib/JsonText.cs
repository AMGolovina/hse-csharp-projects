using System.Globalization;
using System.Text;

namespace MyLib;

/// <summary>Преобразует разобранные значения обратно в валидный JSON.</summary>
internal static class JsonText
{
    public static string Write(object? value)
    {
        return value switch
        {
            null => "null",
            string text => Quote(text),
            bool flag => flag ? "true" : "false",
            JsonNumber number => number.Text,
            Dictionary<string, object?> fields => "{" + string.Join(",",
                fields.Select(field => Quote(field.Key) + ":" + Write(field.Value))) + "}",
            List<object?> items => "[" + string.Join(",", items.Select(Write)) + "]",
            IJSONObject model => "{" + string.Join(",", model.GetAllFields()
                .Select(name => Quote(name) + ":" + model.GetJsonField(name))) + "}",
            _ => throw new FormatException("Неизвестный тип значения JSON.")
        };
    }

    /// <summary>Экранирует строку, оставляя обычные символы Unicode читаемыми.</summary>
    public static string Quote(string text)
    {
        StringBuilder result = new StringBuilder("\"");
        for (int i = 0; i < text.Length; i++)
        {
            char symbol = text[i];
            if (char.IsHighSurrogate(symbol) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
            {
                result.Append(symbol);
                result.Append(text[++i]);
                continue;
            }

            result.Append(symbol switch
            {
                '"' => "\\\"", '\\' => "\\\\", '\n' => "\\n", '\r' => "\\r",
                '\t' => "\\t", '\b' => "\\b", '\f' => "\\f",
                _ when symbol < ' ' || char.IsSurrogate(symbol) => "\\u" +
                    ((int)symbol).ToString("x4", CultureInfo.InvariantCulture),
                _ => symbol.ToString()
            });
        }

        return result.Append('"').ToString();
    }
}
