// Головина Арина Максимовна, группа БПИ244-1, вариант 3, B-side.

using MyLib;
using System.Text.Json;
using System.Xml;
using RazorEngineCore;

namespace Project3_2_GolovinaAM_var3;

/// <summary>Консольное меню анализатора продаж.</summary>
internal class Program
{
    private readonly Integrtion integration = new Integrtion();
    private List<Operation> operations = new List<Operation>();
    private string filePath = "";
    private long nextId = 1;
    private bool dirty;

    public static async Task Main()
    {
        await new Program().RunAsync();
    }

    /// <summary>Загружает файл и повторяет меню после каждой выполненной или отменённой операции.</summary>
    private async Task RunAsync()
    {
        while (filePath.Length == 0)
        {
            try { await OpenAsync(); }
            catch (OperationCanceledException) { return; }
            catch (Exception error) when (IsInputError(error))
            {
                Console.WriteLine($"Ошибка загрузки: {error.Message}");
            }
        }

        while (true)
        {
            PrintMenu();
            string? choice = Console.ReadLine()?.Trim();
            if (choice == null)
            {
                if (dirty) Console.WriteLine("Ввод завершён. Несохранённые изменения остались только в памяти.");
                return;
            }

            try
            {
                switch (choice)
                {
                    case "1":
                        VisualisationOperation.Browse(operations);
                        break;
                    case "2":
                        if (nextId > int.MaxValue) throw new InvalidOperationException("Закончились ID транзакций.");
                        operations.Add(await BaseMenuMethods.AddOperationAsync((int)nextId, integration));
                        nextId++;
                        dirty = true;
                        Console.WriteLine("Транзакция успешно добавлена!");
                        break;
                    case "3":
                        Delete();
                        break;
                    case "4":
                        await EditAsync();
                        break;
                    case "5":
                        if (Save())
                        {
                            Console.WriteLine("Работа программы завершена.");
                            return;
                        }
                        break;
                    case "6":
                        ShowVisualisation();
                        break;
                    case "7":
                        AnalyticsByRegion.DisplayByRegionTabel(operations);
                        break;
                    case "8":
                        await CurrencyMenuAsync();
                        break;
                    case "9":
                        AdvancedAnalysis.ABCAnalysis(operations);
                        break;
                    case "10":
                        AdvancedAnalysis.XYZAnalysis(operations);
                        break;
                    case "11":
                        AdvancedAnalysis.MovingAverageMethod(operations);
                        break;
                    case "12":
                        CreateReport();
                        break;
                    case "13":
                        if (CanOpenOther()) await OpenAsync();
                        break;
                    case "14":
                        Save();
                        break;
                    default:
                        Console.WriteLine("Некорректный выбор. Попробуйте снова.");
                        break;
                }
            }
            catch (TaskCanceledException error)
            {
                Console.WriteLine($"Не удалось получить ответ ЦБ: {error.Message}");
            }
            catch (OperationCanceledException)
            {
                Console.WriteLine("Действие отменено.");
            }
            catch (Exception error) when (IsInputError(error))
            {
                Console.WriteLine($"Ошибка: {error.Message}");
            }
        }
    }

    private static bool IsInputError(Exception error)
    {
        return error is IOException or UnauthorizedAccessException or JsonException or XmlException or
            FormatException or ArgumentException or OverflowException or HttpRequestException or
            TaskCanceledException or InvalidOperationException or NotSupportedException or RazorEngineCompilationException;
    }

    private static void PrintMenu()
    {
        Console.WriteLine("\nАНАЛИЗАТОР ПРОДАЖ");
        Console.WriteLine("1. Просмотреть все транзакции");
        Console.WriteLine("2. Добавить новую транзакцию");
        Console.WriteLine("3. Удалить транзакцию по ID");
        Console.WriteLine("4. Редактировать транзакцию по ID");
        Console.WriteLine("5. Сохранить изменения и выйти");
        Console.WriteLine("6. Визуализация данных");
        Console.WriteLine("7. Аналитика по регионам");
        Console.WriteLine("8. Конвертация валют и курсы ЦБ");
        Console.WriteLine("9. ABC-анализ товаров");
        Console.WriteLine("10. XYZ-анализ товаров");
        Console.WriteLine("11. Прогнозирование продаж");
        Console.WriteLine("12. Сгенерировать HTML-отчёт");
        Console.WriteLine("13. Открыть другой JSON");
        Console.WriteLine("14. Сохранить без выхода");
        Console.Write("Выберите пункт меню: ");
    }

    private async Task OpenAsync()
    {
        string path = Path.GetFullPath(ConsoleInput.Text("Введите путь к файлу JSON", "data/test.json").Trim('"'));
        List<Operation> loaded = BaseMenuMethods.ReadJson(path);
        int before = loaded.Count(operation => operation.PriceRUB == null);
        int after = await integration.FillMissingRatesAsync(loaded);
        operations = loaded;
        nextId = (long)operations.Select(operation => operation.OperationId).DefaultIfEmpty(0).Max() + 1L;
        filePath = path;
        dirty = after < before;
        Console.WriteLine($"Загружено транзакций: {operations.Count}");
        if (after > 0) Console.WriteLine($"Без курса ЦБ: {after}. Их можно дозагрузить в пункте 8.");
    }

    private void Delete()
    {
        int id = ConsoleInput.Integer("ID удаляемой транзакции");
        int removed = operations.RemoveAll(operation => operation.OperationId == id);
        if (removed > 0)
        {
            dirty = true;
            Console.WriteLine("Транзакция удалена.");
        }
        else Console.WriteLine("Транзакция с таким ID не найдена.");
    }

    private async Task EditAsync()
    {
        int id = ConsoleInput.Integer("ID редактируемой транзакции");
        int index = operations.FindIndex(operation => operation.OperationId == id);
        if (index < 0)
        {
            Console.WriteLine("Транзакция с таким ID не найдена.");
            return;
        }

        operations[index] = await BaseMenuMethods.EditOperationAsync(operations[index], integration);
        dirty = true;
        Console.WriteLine("Транзакция успешно обновлена!");
    }

    private void ShowVisualisation()
    {
        while (true)
        {
            Console.WriteLine("1. Таблица  2. Продажи по дням  3. Breakdown Chart по категориям  4. Назад");
            switch (ConsoleInput.Choice("Выберите визуализацию:", "1", "2", "3", "4"))
            {
                case "1": VisualisationOperation.Browse(operations); break;
                case "2": VisualisationOperation.DisplayBarChart(operations); break;
                case "3": VisualisationOperation.DisplayBreakdownChart(operations); break;
                case "4": return;
            }
        }
    }

    private async Task CurrencyMenuAsync()
    {
        string choice = ConsoleInput.Choice("1. Исторический курс  2. Текущий курс  3. Дозагрузить отсутствующие курсы:",
            "1", "2", "3");
        if (choice == "3")
        {
            int before = operations.Count(operation => operation.PriceRUB == null);
            int after = await integration.FillMissingRatesAsync(operations);
            dirty |= after < before;
            Console.WriteLine($"Без курса: {after}");
            return;
        }

        string target = ConsoleInput.Currency("Валюта итоговой суммы");
        bool historical = choice == "1";
        decimal total = await integration.ConvertTotalAsync(operations, target, historical);
        foreach (var group in operations.GroupBy(operation => operation.Currency))
        {
            Console.WriteLine($"Исходная сумма {group.Key}: {VisualisationOperation.Money(group.Sum(op => op.Price))}");
        }

        Console.WriteLine($"Итого ({(historical ? "курс на дату транзакции" : "текущий курс")}): " +
            $"{VisualisationOperation.Money(total)} {target}");
    }

    private bool Save()
    {
        string? destination = ConsoleInput.ConfirmOutputPath("Путь к JSON для сохранения", filePath);
        if (destination == null)
        {
            Console.WriteLine("Сохранение отменено.");
            return false;
        }

        BaseMenuMethods.WriteJson(destination, operations);
        filePath = destination;
        dirty = false;
        Console.WriteLine($"Данные сохранены в {destination}");
        return true;
    }

    private bool CanOpenOther()
    {
        if (!dirty) return true;
        return ConsoleInput.Choice("Есть изменения. 1. Сохранить  2. Открыть без сохранения  3. Отмена:",
            "1", "2", "3") switch
        {
            "1" => Save(),
            "2" => true,
            _ => false
        };
    }

    private void CreateReport()
    {
        Directory.CreateDirectory("reports");
        string? destination = ConsoleInput.ConfirmOutputPath("Путь к HTML-отчёту", "reports/sales-report.html");
        if (destination == null) return;
        if (Path.GetExtension(destination).ToLowerInvariant() is not (".html" or ".htm"))
        {
            throw new FormatException("Выберите имя файла с расширением .html.");
        }

        HtmlReport.Generate(destination, operations);
        Console.WriteLine($"Отчёт сохранён: {destination}");
    }
}
