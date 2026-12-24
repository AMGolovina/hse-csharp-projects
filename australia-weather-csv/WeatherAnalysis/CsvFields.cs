using System.Text;

namespace AustraliaWeather;

/// <summary>Разбирает и формирует записи CSV с запятыми и двойными кавычками.</summary>
internal static class CsvFields
{
    /// <summary>Считывает одну логическую запись, в том числе с переносом строки внутри кавычек.</summary>
    /// <param name="reader">Источник текста, открытый вызывающим кодом.</param>
    /// <returns>Поля записи или null, если больше записей нет.</returns>
    /// <exception cref="FormatException">Кавычки расположены неверно или поле не закрыто.</exception>
    /// <exception cref="IOException">Ошибка чтения источника.</exception>
    public static string[]? ReadRecord(TextReader reader)
    {
        if (reader.Peek() == -1)
        {
            return null;
        }

        List<string> fields = new List<string>();
        StringBuilder field = new StringBuilder();
        bool inQuotes = false;
        bool closedQuote = false;
        int next;

        while ((next = reader.Read()) != -1)
        {
            char symbol = (char)next;
            if (inQuotes)
            {
                if (symbol != '"')
                {
                    field.Append(symbol);
                }
                else if (reader.Peek() == '"')
                {
                    reader.Read();
                    field.Append('"');
                }
                else
                {
                    inQuotes = false;
                    closedQuote = true;
                }
            }
            else if (symbol == ',')
            {
                fields.Add(field.ToString());
                field.Clear();
                closedQuote = false;
            }
            else if (symbol is '\r' or '\n')
            {
                if (symbol == '\r' && reader.Peek() == '\n')
                {
                    reader.Read();
                }

                break;
            }
            else if (closedQuote || (symbol == '"' && field.Length > 0))
            {
                throw new FormatException("Неверное расположение кавычек в CSV.");
            }
            else if (symbol == '"')
            {
                inQuotes = true;
            }
            else
            {
                field.Append(symbol);
            }
        }

        if (inQuotes)
        {
            throw new FormatException("Незакрытые кавычки в конце CSV.");
        }

        fields.Add(field.ToString());
        return fields.ToArray();
    }

    /// <summary>Соединяет поля в CSV-запись с экранированием специальных символов.</summary>
    /// <param name="fields">Значения полей в порядке столбцов.</param>
    /// <returns>Запись без завершающего перевода строки.</returns>
    public static string FormatRecord(IEnumerable<string> fields)
    {
        return string.Join(",", fields.Select(EscapeField));
    }

    /// <summary>Экранирует одно поле при наличии запятых, кавычек или переносов строки.</summary>
    /// <param name="field">Исходное значение поля.</param>
    /// <returns>Поле в формате CSV.</returns>
    private static string EscapeField(string field)
    {
        return field.Contains(',') || field.Contains('"') || field.Contains('\r') || field.Contains('\n')
            ? "\"" + field.Replace("\"", "\"\"") + "\""
            : field;
    }
}
