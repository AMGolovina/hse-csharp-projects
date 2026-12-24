using System.Text;

namespace MyLib;

/// <summary>Читает и записывает коллекцию культов через стандартные потоки Console.</summary>
public static class JsonParser
{
    /// <summary>Разбирает файл целиком; при ошибке не возвращает частично прочитанную коллекцию.</summary>
    public static List<IJSONObject> ReadJson()
    {
        StringBuilder input = new StringBuilder();
        string? line;
        while ((line = Console.ReadLine()) != null)
        {
            input.AppendLine(line);
        }

        return Parse(input.ToString());
    }

    /// <summary>Разбирает исходный JSON с корневым объектом elements.</summary>
    public static List<IJSONObject> Parse(string json)
    {
        if (new JsonReader(json).Read() is not Dictionary<string, object?> root ||
            !root.TryGetValue("elements", out object? value) || value is not List<object?> items)
        {
            throw new FormatException("Ожидается объект JSON с массивом elements.");
        }

        return items.Select(item => item is Dictionary<string, object?> fields
            ? (IJSONObject)new Cult(fields)
            : throw new FormatException("Каждый элемент коллекции должен быть объектом JSON.")).ToList();
    }

    /// <summary>Преобразует коллекцию объектов в документ с исходной структурой.</summary>
    public static string ToJson(IEnumerable<IJSONObject> cults)
    {
        return "{\n  \"elements\": [\n" +
            string.Join(",\n", cults.Select(cult => "    " + JsonText.Write(cult))) + "\n  ]\n}";
    }

    /// <summary>Выводит документ в стандартный поток вывода.</summary>
    public static void WriteJson(IEnumerable<IJSONObject> cults)
    {
        Console.WriteLine(ToJson(cults));
    }

    /// <summary>Возвращает true, если значение поля является строкой или числом.</summary>
    public static bool IsScalarField(IJSONObject model, string name)
    {
        object? value = new JsonReader(model.GetJsonField(name)).Read();
        return value is string or JsonNumber;
    }

    /// <summary>Сравнивает числовые поля численно, а строковые — в порядке сортировки строк.</summary>
    public static int CompareFields(IJSONObject left, IJSONObject right, string name)
    {
        string? a = left.GetField(name);
        string? b = right.GetField(name);
        if (a == null || b == null)
        {
            return a == b ? 0 : a == null ? 1 : -1;
        }

        if (new JsonReader(left.GetJsonField(name)).Read() is JsonNumber &&
            new JsonReader(right.GetJsonField(name)).Read() is JsonNumber &&
            double.TryParse(a, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double x) &&
            double.TryParse(b, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double y))
        {
            return x.CompareTo(y);
        }

        return StringComparer.OrdinalIgnoreCase.Compare(a, b);
    }
}
