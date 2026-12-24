using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace MyLib;

/// <summary>Загрузка, сохранение и изменение списка транзакций.</summary>
public static class BaseMenuMethods
{
    private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        PropertyNameCaseInsensitive = true
    };

    /// <summary>Читает старый и новый формат JSON, проверяет обязательные поля и уникальность ID.</summary>
    public static List<Operation> ReadJson(string path)
    {
        using FileStream file = File.OpenRead(path);
        List<Operation?> rows = JsonSerializer.Deserialize<List<Operation?>>(file, JsonOptions)
            ?? throw new FormatException("В файле должен быть массив транзакций.");

        List<Operation> operations = new List<Operation>();
        HashSet<int> ids = new HashSet<int>();
        for (int i = 0; i < rows.Count; i++)
        {
            Operation operation = rows[i] ?? throw new FormatException($"Запись {i + 1} пуста.");
            try
            {
                Validate(operation);
                if (!ids.Add(operation.OperationId))
                {
                    throw new FormatException($"Повторяется ID {operation.OperationId}.");
                }
            }
            catch (Exception error) when (error is FormatException or OverflowException)
            {
                throw new FormatException($"Запись {i + 1}: {error.Message}", error);
            }

            operations.Add(operation);
        }

        return operations;
    }

    public static void Validate(Operation operation)
    {
        if (operation.OperationId <= 0 || operation.ProductId <= 0 || operation.Quantity <= 0 ||
            operation.PricePerUnit < 0 || operation.OperationDate == default ||
            string.IsNullOrWhiteSpace(operation.ProductName) ||
            string.IsNullOrWhiteSpace(operation.ProductCategory) ||
            string.IsNullOrWhiteSpace(operation.Region) ||
            string.IsNullOrWhiteSpace(operation.Currency))
        {
            throw new FormatException("Некорректная дата, ID, количество, цена или отсутствует обязательное поле.");
        }

        operation.Currency = Integrtion.NormalizeCurrency(operation.Currency);
        operation.OperationDate = operation.OperationDate.Date;
        if (operation.Currency == "RUB") operation.ExchangeRate = 1m;
        if (operation.ExchangeRate is <= 0)
        {
            throw new FormatException("Курс валюты должен быть больше нуля.");
        }

        _ = operation.Price;
        _ = operation.PriceRUB;
    }

    /// <summary>Генерирует новый ID, сохраняя уникальность среди существующих записей.</summary>
    public static int NextId(IEnumerable<Operation> operations)
    {
        return checked(operations.Select(operation => operation.OperationId).DefaultIfEmpty(0).Max() + 1);
    }

    /// <summary>Запрашивает данные и получает курс до добавления записи в коллекцию.</summary>
    public static async Task<Operation> AddOperationAsync(int id, Integrtion integration)
    {
        Operation operation = new Operation { OperationId = id };
        ReadFields(operation, null);
        Validate(operation);
        await integration.UpdateRateAsync(operation);
        return operation;
    }

    /// <summary>Редактирует копию; изменённый день или валюта требуют нового курса ЦБ.</summary>
    public static async Task<Operation> EditOperationAsync(Operation original, Integrtion integration)
    {
        Operation operation = original.Copy();
        ReadFields(operation, original);
        bool changedRate = operation.Currency != original.Currency || operation.OperationDate.Date != original.OperationDate.Date;
        if (changedRate) operation.ExchangeRate = null;
        Validate(operation);
        if (changedRate || operation.ExchangeRate == null)
        {
            await integration.UpdateRateAsync(operation);
        }

        return operation;
    }

    private static void ReadFields(Operation operation, Operation? current)
    {
        operation.OperationDate = ConsoleInput.Date("Дата транзакции", current?.OperationDate);
        operation.ProductId = ConsoleInput.Integer("ID товара", current: current?.ProductId);
        operation.ProductCategory = ConsoleInput.Text("Категория товара", current?.ProductCategory);
        operation.ProductName = ConsoleInput.Text("Наименование товара", current?.ProductName);
        operation.Quantity = ConsoleInput.Integer("Количество", current: current?.Quantity);
        operation.PricePerUnit = ConsoleInput.Money("Цена за единицу", current?.PricePerUnit);
        operation.Currency = ConsoleInput.Currency("Валюта", current?.Currency);
        operation.Region = ConsoleInput.Text("Регион", current?.Region);
    }

    /// <summary>Записывает исходную и рублёвую суммы, сохраняя формат массива JSON.</summary>
    public static void WriteJson(string path, List<Operation> operations)
    {
        WriteFile(path, JsonSerializer.Serialize(operations, JsonOptions));
    }

    /// <summary>Сначала записывает временный файл, затем заменяет целевой полностью готовым содержимым.</summary>
    public static void WriteFile(string path, string content)
    {
        string fullPath = Path.GetFullPath(path);
        string temporary = Path.Combine(Path.GetDirectoryName(fullPath)!, Path.GetRandomFileName());
        FileStream stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        try
        {
            using (stream)
            {
                using StreamWriter writer = new StreamWriter(stream, new UTF8Encoding(false));
                writer.Write(content);
            }

            File.Move(temporary, fullPath, true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    /// <summary>Возвращает точную сумму в рублях. Отсутствующий курс нельзя считать нулевой продажей.</summary>
    public static decimal Rubles(Operation operation)
    {
        return operation.PriceRUB ?? throw new InvalidOperationException(
            $"Нет курса для транзакции {operation.OperationId}. Дозагрузите курсы в пункте 8.");
    }
}
