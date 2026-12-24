namespace MyLib;

/// <summary>Представляет вложенный слот культа, его обязательные и запрещённые аспекты.</summary>
public class Slot : JsonObjectModel
{
    public string Id => GetField("id")!;
    public string Label => GetField("label")!;
    public string ActionId => GetField("actionid") ?? GetField("actionId") ?? "";
    public IReadOnlyDictionary<string, int> Required => ReadNumbers("required");
    public IReadOnlyDictionary<string, int> Forbidden => ReadNumbers("forbidden");
    public string Description => GetField("description")!;

    public Slot()
    {
        SetValue("id", "");
        SetValue("label", "");
        SetValue("actionid", "");
        SetValue("required", new Dictionary<string, object?>());
        SetValue("forbidden", new Dictionary<string, object?>());
        SetValue("description", "");
    }

    internal Slot(Dictionary<string, object?> fields) : this()
    {
        // Поддерживаем оба регистра actionid и actionId, сохраняя исходное имя поля.
        if (fields.ContainsKey("actionId") && !fields.ContainsKey("actionid"))
        {
            RemoveValue("actionid");
        }

        foreach (var field in fields)
        {
            SetValue(field.Key, field.Value);
        }
    }

    protected override object? Normalize(string fieldName, object? value)
    {
        return fieldName switch
        {
            "id" or "label" or "description" or "actionid" or "actionId" => TextValue(value, fieldName),
            "required" or "forbidden" => NumberMap(value, fieldName),
            _ => value
        };
    }
}
