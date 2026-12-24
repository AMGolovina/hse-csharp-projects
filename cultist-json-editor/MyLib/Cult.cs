namespace MyLib;

/// <summary>Представляет культ, его аспекты, слоты и остальные исходные поля.</summary>
public class Cult : JsonObjectModel
{
    public string Id => GetField("id")!;
    public string Label => GetField("label")!;
    public string Description => GetField("description")!;
    public string Icon => GetField("icon")!;
    public IReadOnlyDictionary<string, int> Aspects => ReadNumbers("aspects");
    public bool Unique => (bool)GetValue("unique")!;
    public IReadOnlyList<Slot> Slots => ((List<object?>)GetValue("slots")!).Cast<Slot>().ToList().AsReadOnly();

    /// <summary>Создаёт культ со значениями по умолчанию для отсутствующих ключей.</summary>
    public Cult()
    {
        SetValue("id", "");
        SetValue("label", "");
        SetValue("description", "");
        SetValue("unique", false);
        SetValue("aspects", new Dictionary<string, object?>());
        SetValue("slots", new List<object?>());
        SetValue("icon", "");
    }

    internal Cult(Dictionary<string, object?> fields) : this()
    {
        foreach (var field in fields)
        {
            SetValue(field.Key, field.Value);
        }
    }

    /// <summary>Проверяет типы известных полей и создаёт объекты Slot для вложенных записей.</summary>
    protected override object? Normalize(string fieldName, object? value)
    {
        switch (fieldName)
        {
            case "id":
            case "label":
            case "description":
            case "icon":
                return TextValue(value, fieldName);
            case "unique":
                return value is bool flag ? flag : throw new FormatException("Поле unique должно быть true или false.");
            case "aspects":
                return NumberMap(value, fieldName);
            case "slots":
                if (value is not List<object?> items)
                {
                    throw new FormatException("Поле slots должно быть массивом объектов.");
                }

                return items.Select(item => item switch
                {
                    Dictionary<string, object?> slot => (object?)new Slot(slot),
                    _ => throw new FormatException("Слот должен быть объектом JSON.")
                }).ToList();
            default:
                return value;
        }
    }
}
