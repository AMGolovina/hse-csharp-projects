// Головина Арина Максимовна, группа БПИ244-1, вариант 3.

namespace MyLib;

/// <summary>Консольное меню для работы с коллекцией культов.</summary>
public class Program
{
    private readonly CultCollection collection = new CultCollection();
    private readonly CultFiles files = new CultFiles(true);

    public static void Main(string[] args)
    {
        new Program().Run();
    }

    /// <summary>Повторяет меню до выбора выхода или завершения ввода.</summary>
    public void Run()
    {
        while (true)
        {
            Console.WriteLine("\n1. Ввести данные (консоль/файл)");
            Console.WriteLine("2. Отфильтровать данные");
            Console.WriteLine("3. Отсортировать данные");
            Console.WriteLine("4. Догрузить данные");
            Console.WriteLine("5. Редактировать данные");
            Console.WriteLine("6. Удалить данные");
            Console.WriteLine("7. Объединить данные из двух файлов");
            Console.WriteLine("8. Вывести данные (консоль/файл)");
            Console.WriteLine("9. Выход");
            Console.Write("Выберите пункт меню: ");
            string? choice = Console.ReadLine();
            if (choice is null or "9")
            {
                Console.WriteLine("Работа программы завершена!");
                return;
            }

            try
            {
                switch (choice)
                {
                    case "1":
                        collection.Replace(ReadData());
                        Console.WriteLine($"Загружено культов: {collection.Records.Count}");
                        break;
                    case "2":
                        Filter();
                        break;
                    case "3":
                        Sort();
                        break;
                    case "4":
                        collection.Add(ReadData());
                        Console.WriteLine($"Данные догружены. Всего: {collection.Records.Count}");
                        break;
                    case "5":
                        Edit();
                        break;
                    case "6":
                        Delete();
                        break;
                    case "7":
                        Merge();
                        break;
                    case "8":
                        Output();
                        break;
                    default:
                        Console.WriteLine("Некорректный выбор. Попробуйте снова.");
                        break;
                }
            }
            catch (FormatException error)
            {
                Console.WriteLine($"Некорректный JSON или значение: {error.Message}");
            }
            catch (ArgumentException error)
            {
                Console.WriteLine($"Некорректные данные: {error.Message}");
            }
            catch (UnauthorizedAccessException)
            {
                Console.WriteLine("Нет доступа к файлу.");
            }
            catch (IOException error)
            {
                Console.WriteLine($"Ошибка работы с файлом: {error.Message}");
            }
            catch (NotSupportedException error)
            {
                Console.WriteLine($"Неподдерживаемый путь: {error.Message}");
            }
            catch (OperationCanceledException)
            {
                Console.WriteLine("Действие отменено.");
            }
        }
    }

    /// <summary>Запрашивает источник и возвращает полностью проверенные записи.</summary>
    private List<IJSONObject> ReadData()
    {
        switch (Choose("1. Ввести через консоль   2. Считать из файла", "1", "2"))
        {
            case "1":
                Console.WriteLine("Вставьте JSON. В последней строке отдельно напишите END.");
                List<string> lines = new List<string>();
                string? line;
                while ((line = Console.ReadLine()) != null && line != "END")
                {
                    lines.Add(line);
                }
                return files.ReadText(string.Join("\n", lines));
            default:
                return files.Read(ReadRequired("Введите путь к файлу: "));
        }
    }

    private void Filter()
    {
        string field = SelectField(collection.ScalarFields(), "для фильтрации");
        string[] values = collection.Values(field);
        PrintItems(values);
        Console.WriteLine($"Поле для фильтрации: {field}");
        while (true)
        {
            string[] input = ReadRequired("Введите номера значений через запятую: ").Split(',');
            if (input.All(item => int.TryParse(item, out int index) && index >= 1 && index <= values.Length))
            {
                collection.Filter(field, input.Select(item => values[int.Parse(item) - 1]));
                JsonParser.WriteJson(collection.Records);
                return;
            }

            Console.WriteLine("Введите корректные номера.");
        }
    }

    private void Sort()
    {
        string field = SelectField(collection.ScalarFields(), "для сортировки");
        bool ascending = Choose("Сортировка: 1. По возрастанию   2. По убыванию", "1", "2") == "1";
        collection.Sort(field, ascending);
        Console.WriteLine($"Поле сортировки: {field}");
        JsonParser.WriteJson(collection.Records);
    }

    /// <summary>Редактирует копию объекта, сохраняя изменения после подтверждения всех полей.</summary>
    private void Edit()
    {
        string id = ReadRequired("Введите id культа для редактирования: ");
        IJSONObject cult = collection.GetForEdit(id);
        while (true)
        {
            string[] fields = cult.GetAllFields().Where(field => field != "id").ToArray();
            PrintItems(fields);
            Console.WriteLine("0. Сохранить изменения");
            int index = ReadIndex("Выберите поле: ", fields.Length + 1, allowZero: true);
            if (index == 0)
            {
                collection.Add(new[] { cult });
                Console.WriteLine("Культ успешно отредактирован!");
                return;
            }

            string field = fields[index - 1];
            Console.WriteLine($"Текущее значение {field}: {cult.GetField(field)}");
            Console.WriteLine("Введите новое значение (объекты и массивы — в формате JSON):");
            string? value = Console.ReadLine();
            if (value == null)
            {
                throw new OperationCanceledException();
            }

            try
            {
                cult.SetField(field, value);
            }
            catch (FormatException error)
            {
                Console.WriteLine($"Некорректное значение: {error.Message}");
            }
        }
    }

    private void Delete()
    {
        string id = ReadRequired("Введите id культа для удаления: ");
        Console.WriteLine(collection.Delete(id) ? "Культ успешно удален!" : "Культ с таким id не найден.");
    }

    /// <summary>Объединяет два указанных файла и сохраняет итог только после выбора всех конфликтов.</summary>
    private void Merge()
    {
        string first = ReadRequired("Введите путь к первому файлу: ");
        string second = ReadRequired("Введите путь ко второму файлу: ");
        List<IJSONObject> merged = collection.Merge(files.Read(first), files.Read(second), (a, b) =>
        {
            Console.WriteLine($"Спорный культ {a.GetField("id")}:");
            Console.WriteLine("1. " + JsonParser.ToJson(new[] { a }));
            Console.WriteLine("2. " + JsonParser.ToJson(new[] { b }));
            return Choose("Какую версию оставить? (1/2)", "1", "2") == "1" ? a : b;
        });
        string destination = ReadRequired("Введите путь для сохранения объединения: ");
        files.Write(destination, merged);
        collection.Replace(merged);
        Console.WriteLine($"Данные объединены. Всего: {collection.Records.Count}");
    }

    private void Output()
    {
        if (Choose("1. Вывести в консоль   2. Сохранить в файл", "1", "2") == "1")
        {
            JsonParser.WriteJson(collection.Records);
        }
        else
        {
            files.Write(ReadRequired("Введите путь для сохранения: "), collection.Records);
            Console.WriteLine("Данные успешно сохранены!");
        }
    }

    private static string SelectField(string[] fields, string purpose)
    {
        if (fields.Length == 0)
        {
            throw new ArgumentException("Нет доступных полей. Сначала загрузите данные.");
        }

        Console.WriteLine($"Поля {purpose}:");
        PrintItems(fields);
        return fields[ReadIndex("Выберите номер поля: ", fields.Length) - 1];
    }

    private static int ReadIndex(string prompt, int count, bool allowZero = false)
    {
        while (true)
        {
            if (int.TryParse(ReadRequired(prompt), out int index) && index >= (allowZero ? 0 : 1) &&
                index <= (allowZero ? count - 1 : count))
            {
                return index;
            }

            Console.WriteLine("Некорректный номер.");
        }
    }

    private static void PrintItems(string[] items)
    {
        for (int i = 0; i < items.Length; i++)
        {
            Console.WriteLine($"{i + 1}. {items[i]}");
        }
    }

    private static string Choose(string prompt, params string[] choices)
    {
        while (true)
        {
            string value = ReadRequired(prompt + "\n");
            if (choices.Contains(value))
            {
                return value;
            }

            Console.WriteLine("Некорректный выбор.");
        }
    }

    private static string ReadRequired(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string? value = Console.ReadLine()?.Trim();
            if (value == null)
            {
                throw new OperationCanceledException();
            }

            if (value.Length > 0)
            {
                return value;
            }

            Console.WriteLine("Введите непустое значение.");
        }
    }
}
