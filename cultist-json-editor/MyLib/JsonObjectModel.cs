namespace MyLib;

/// <summary>Хранит поля модели и обеспечивает общий интерфейс чтения и редактирования.</summary>
public abstract class JsonObjectModel : IJSONObject
{
    private readonly Dictionary<string, object?> fields = new Dictionary<string, object?>(StringComparer.Ordinal);

    protected JsonObjectModel() { }

    protected void SetValue(string fieldName, object? value)
    {
        fields[fieldName] = Normalize(fieldName, value);
    }

    protected void RemoveValue(string fieldName)
    {
        fields.Remove(fieldName);
    }

    protected object? GetValue(string name) => fields.GetValueOrDefault(name);

    protected abstract object? Normalize(string fieldName, object? value);

    public IEnumerable<string> GetAllFields() => fields.Keys.ToArray();

    public string? GetField(string fieldName)
    {
        return fields.TryGetValue(fieldName, out object? value)
            ? value as string ?? JsonText.Write(value)
            : null;
    }

    public string GetJsonField(string fieldName)
    {
        return JsonText.Write(fields[fieldName]);
    }

    /// <summary>Строковые поля принимают текст; остальные поля принимают значение в формате JSON.</summary>
    public void SetField(string fieldName, string value)
    {
        if (!fields.TryGetValue(fieldName, out object? previous))
        {
            throw new KeyNotFoundException($"Поле {fieldName} отсутствует.");
        }

        SetValue(fieldName, previous is string ? value : new JsonReader(value).Read());
    }

    protected IReadOnlyDictionary<string, int> ReadNumbers(string fieldName)
    {
        var values = (Dictionary<string, object?>)GetValue(fieldName)!;
        return new System.Collections.ObjectModel.ReadOnlyDictionary<string, int>(values.ToDictionary(
            pair => pair.Key, pair => int.Parse(((JsonNumber)pair.Value!).Text, System.Globalization.CultureInfo.InvariantCulture)));
    }

    protected static string TextValue(object? value, string field)
    {
        return value is string text ? text : throw new FormatException($"Поле {field} должно быть строкой.");
    }

    protected static Dictionary<string, object?> NumberMap(object? value, string field)
    {
        if (value is not Dictionary<string, object?> map ||
            map.Values.Any(item => item is not JsonNumber number ||
                !int.TryParse(number.Text, System.Globalization.NumberStyles.AllowLeadingSign,
                    System.Globalization.CultureInfo.InvariantCulture, out _)))
        {
            throw new FormatException($"Поле {field} должно быть объектом с целыми числами.");
        }

        return map;
    }
}
