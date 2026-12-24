namespace MyLib;

/// <summary>Хранит фильтры и сортировки в порядке их добавления, не меняя исходные транзакции.</summary>
public class OperationView
{
    private readonly List<(string Description, Func<IEnumerable<Operation>, IEnumerable<Operation>> Apply)> rules = new();

    public string[] Descriptions => rules.Select(rule => rule.Description).ToArray();

    public void AddFilter(string description, Func<Operation, bool> predicate)
    {
        rules.Add((description, source => source.Where(predicate)));
    }

    public void AddSort(string description, Func<IEnumerable<Operation>, IEnumerable<Operation>> sort)
    {
        rules.Add((description, sort));
    }

    public void RemoveAt(int index)
    {
        rules.RemoveAt(index);
    }

    public void Clear() => rules.Clear();

    /// <summary>Применяет каждый шаг последовательно, от первого до последнего.</summary>
    public List<Operation> Apply(IEnumerable<Operation> operations)
    {
        foreach (var rule in rules)
        {
            operations = rule.Apply(operations);
        }

        return operations.ToList();
    }
}
