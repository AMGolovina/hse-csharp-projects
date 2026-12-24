using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace MyLib;

/// <summary>Последовательно разбирает символы JSON согласно RFC 8259.</summary>
internal sealed class JsonReader
{
    private static readonly Regex NumberPattern = new Regex(@"\G-?(?:0|[1-9][0-9]*)(?:\.[0-9]+)?(?:[eE][+-]?[0-9]+)?");
    private readonly string text;
    private int index;

    public JsonReader() : this("") { }

    public JsonReader(string text)
    {
        this.text = text;
    }

    /// <summary>Читает одно значение и проверяет, что после него нет посторонних символов.</summary>
    public object? Read()
    {
        object? value = ReadValue(0);
        SkipWhitespace();
        if (index != text.Length)
        {
            throw Error("После JSON обнаружены лишние символы");
        }

        return value;
    }

    private object? ReadValue(int depth)
    {
        if (depth > 256)
        {
            throw Error("Слишком большая вложенность");
        }

        SkipWhitespace();
        if (index == text.Length)
        {
            throw Error("Ожидалось значение");
        }

        return text[index] switch
        {
            '{' => ReadObject(depth + 1),
            '[' => ReadArray(depth + 1),
            '"' => ReadString(),
            't' => ReadLiteral("true", true),
            'f' => ReadLiteral("false", false),
            'n' => ReadLiteral("null", null),
            '-' or >= '0' and <= '9' => ReadNumber(),
            _ => throw Error("Недопустимое значение")
        };
    }

    /// <summary>Разбирает пары ключ–значение, учитывая вложенные массивы и объекты.</summary>
    private Dictionary<string, object?> ReadObject(int depth)
    {
        Expect('{');
        Dictionary<string, object?> fields = new Dictionary<string, object?>(StringComparer.Ordinal);
        if (Take('}'))
        {
            return fields;
        }

        do
        {
            SkipWhitespace();
            string key = ReadString();
            Expect(':');
            fields[key] = ReadValue(depth);
        } while (Take(','));

        Expect('}');
        return fields;
    }

    private List<object?> ReadArray(int depth)
    {
        Expect('[');
        List<object?> values = new List<object?>();
        if (Take(']'))
        {
            return values;
        }

        do
        {
            values.Add(ReadValue(depth));
        } while (Take(','));

        Expect(']');
        return values;
    }

    /// <summary>Читает строку, декодируя экранированные символы и Unicode.</summary>
    private string ReadString()
    {
        Expect('"');
        StringBuilder result = new StringBuilder();
        while (index < text.Length)
        {
            char symbol = text[index++];
            if (symbol == '"')
            {
                return result.ToString();
            }

            if (symbol < ' ')
            {
                throw Error("Управляющий символ внутри строки");
            }

            if (symbol != '\\')
            {
                result.Append(symbol);
                continue;
            }

            if (index == text.Length)
            {
                throw Error("Незавершённое экранирование");
            }

            char escaped = text[index++];
            result.Append(escaped switch
            {
                '"' => '"', '\\' => '\\', '/' => '/', 'b' => '\b', 'f' => '\f',
                'n' => '\n', 'r' => '\r', 't' => '\t', 'u' => ReadUnicode(),
                _ => throw Error("Недопустимое экранирование")
            });
        }

        throw Error("Строка не закрыта");
    }

    private char ReadUnicode()
    {
        if (index + 4 > text.Length ||
            !ushort.TryParse(text.AsSpan(index, 4), NumberStyles.AllowHexSpecifier,
                CultureInfo.InvariantCulture, out ushort code))
        {
            throw Error("Некорректное Unicode-экранирование");
        }

        index += 4;
        return (char)code;
    }

    private JsonNumber ReadNumber()
    {
        Match match = NumberPattern.Match(text, index);
        if (!match.Success)
        {
            throw Error("Некорректное число");
        }

        index += match.Length;
        return new JsonNumber(match.Value);
    }

    private object? ReadLiteral(string token, object? value)
    {
        if (!text.AsSpan(index).StartsWith(token, StringComparison.Ordinal))
        {
            throw Error("Неизвестный литерал");
        }

        index += token.Length;
        return value;
    }

    private bool Take(char symbol)
    {
        SkipWhitespace();
        if (index >= text.Length || text[index] != symbol)
        {
            return false;
        }

        index++;
        return true;
    }

    private void Expect(char symbol)
    {
        if (!Take(symbol))
        {
            throw Error($"Ожидался символ {symbol}");
        }
    }

    private void SkipWhitespace()
    {
        while (index < text.Length && text[index] is ' ' or '\t' or '\n' or '\r')
        {
            index++;
        }
    }

    private FormatException Error(string message)
    {
        return new FormatException($"{message} (позиция {index + 1}).");
    }
}
