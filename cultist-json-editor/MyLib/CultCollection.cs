namespace MyLib;

/// <summary>Выполняет операции над коллекцией культов без привязки к интерфейсу приложения.</summary>
public class CultCollection
{
    private List<IJSONObject> cults = new List<IJSONObject>();
    public IReadOnlyList<IJSONObject> Records => cults.AsReadOnly();

    /// <summary>Заменяет набор новым. Повторяющиеся непустые id обновляются последней записью.</summary>
    public void Replace(IEnumerable<IJSONObject> records)
    {
        CultCollection replacement = new CultCollection();
        replacement.Add(records);
        cults = replacement.cults;
    }

    /// <summary>Добавляет записи либо заменяет старые записи с тем же id на месте.</summary>
    public void Add(IEnumerable<IJSONObject> records)
    {
        foreach (IJSONObject record in records)
        {
            string? id = record.GetField("id");
            int index = string.IsNullOrEmpty(id) ? -1 : cults.FindIndex(c => c.GetField("id") == id);
            if (index < 0)
            {
                cults.Add(record);
            }
            else
            {
                cults[index] = record;
            }
        }
    }

    public IJSONObject? Find(string id) => cults.Find(c => c.GetField("id") == id);

    public bool Delete(string id) => cults.RemoveAll(c => c.GetField("id") == id) > 0;

    /// <summary>Возвращает копию записи для редактирования или новый культ с введённым id.</summary>
    public IJSONObject GetForEdit(string id)
    {
        IJSONObject? current = Find(id);
        if (current != null)
        {
            return JsonParser.Parse(JsonParser.ToJson(new[] { current }))[0];
        }

        Cult newCult = new Cult();
        newCult.SetField("id", id);
        return newCult;
    }

    /// <summary>Выбирает только поля, которые содержат строки или числа.</summary>
    public string[] ScalarFields()
    {
        return cults.SelectMany(c => c.GetAllFields()).Distinct()
            .Where(name => cults.All(c => c.GetField(name) == null || JsonParser.IsScalarField(c, name)))
            .ToArray();
    }

    public string[] Values(string field)
    {
        return cults.Select(c => c.GetField(field)).OfType<string>().Distinct().ToArray();
    }

    /// <summary>Оставляет записи, значения поля которых точно совпадают с выбранными.</summary>
    public void Filter(string field, IEnumerable<string> values)
    {
        HashSet<string> allowed = new HashSet<string>(values, StringComparer.Ordinal);
        cults = cults.Where(c => c.GetField(field) is string value && allowed.Contains(value)).ToList();
    }

    public void Sort(string field, bool ascending)
    {
        var comparer = Comparer<IJSONObject>.Create((a, b) => JsonParser.CompareFields(a, b, field));
        cults = (ascending ? cults.OrderBy(c => c, comparer) : cults.OrderByDescending(c => c, comparer)).ToList();
    }

    /// <summary>Независимо объединяет два набора. При конфликте запрашивает выбор через переданную функцию.</summary>
    public List<IJSONObject> Merge(IEnumerable<IJSONObject> first, IEnumerable<IJSONObject> second,
        Func<IJSONObject, IJSONObject, IJSONObject> choose)
    {
        CultCollection result = new CultCollection();
        result.Replace(first);
        CultCollection other = new CultCollection();
        other.Replace(second);
        foreach (IJSONObject record in other.Records)
        {
            string? id = record.GetField("id");
            IJSONObject? original = string.IsNullOrEmpty(id) ? null : result.Find(id);
            result.Add(new[] { original == null ? record : choose(original, record) });
        }

        return result.cults;
    }
}
