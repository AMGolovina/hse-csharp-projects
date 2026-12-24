namespace MyLib;

/// <summary>Интерфейс для работы с объектами JSON.</summary>
public interface IJSONObject
{
    /// <summary>Возвращает имена всех полей объекта.</summary>
    IEnumerable<string> GetAllFields();

    /// <summary>Возвращает текстовое значение поля или null, если поля нет.</summary>
    string? GetField(string fieldName);

    /// <summary>Возвращает значение в формате JSON для записи без потери типа данных.</summary>
    string GetJsonField(string fieldName);

    /// <summary>Присваивает полю новое значение. Для неизвестных полей выбрасывает KeyNotFoundException.</summary>
    void SetField(string fieldName, string value);
}
