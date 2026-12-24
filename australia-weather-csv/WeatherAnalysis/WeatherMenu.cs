using System.Text;

namespace AustraliaWeather;

/// <summary>Управляет командами меню, активным набором и сохранением отчётов.</summary>
internal sealed class WeatherMenu
{
    private readonly WeatherCsvReader reader = new WeatherCsvReader();
    private readonly WeatherCsvWriter writer = new WeatherCsvWriter(Path.GetFullPath("reports"));
    private readonly WeatherConsoleView view = new WeatherConsoleView();
    private WeatherDataset? dataset;
    private string? inputPath;

    /// <summary>Принимает команды до выхода из программы или окончания ввода.</summary>
    public void Run()
    {
        while (true)
        {
            ShowMenu();
            string? command = Console.ReadLine()?.Trim();
            if (command is null or "4")
            {
                return;
            }

            try
            {
                HandleCommand(command);
            }
            catch (FormatException error)
            {
                Console.WriteLine($"Ошибка формата: {error.Message}");
            }
            catch (DecoderFallbackException)
            {
                Console.WriteLine("Не удалось прочитать файл в кодировке UTF-8.");
            }
            catch (FileNotFoundException)
            {
                Console.WriteLine("Файл не найден.");
            }
            catch (DirectoryNotFoundException)
            {
                Console.WriteLine("Каталог не найден.");
            }
            catch (UnauthorizedAccessException)
            {
                Console.WriteLine("Нет доступа к файлу или каталогу.");
            }
            catch (IOException error)
            {
                Console.WriteLine($"Ошибка работы с файлом: {error.Message}");
            }
            catch (ArgumentException)
            {
                Console.WriteLine("Введён некорректный путь к файлу.");
            }
            catch (NotSupportedException)
            {
                Console.WriteLine("Формат пути к файлу не поддерживается.");
            }
        }
    }

    /// <summary>Показывает команды, доступные на текущем этапе работы.</summary>
    private void ShowMenu()
    {
        Console.WriteLine();
        Console.WriteLine("Погода в Австралии");
        Console.WriteLine(dataset == null ? "1. Загрузить CSV" : "1. Сменить набор данных");
        if (dataset != null)
        {
            Console.WriteLine("2. Показать погоду Сиднея за 2009–2010 годы");
            Console.WriteLine("2.1. Сохранить выборку по Сиднею");
            Console.WriteLine("3. Показать сводную статистику");
            Console.WriteLine("5. Показать солнечные дни");
            Console.WriteLine("5.1. Сохранить солнечные дни");
            Console.WriteLine("6. Показать группы по локациям и осадкам");
            Console.WriteLine("6.1. Сохранить сгруппированные записи");
        }

        Console.WriteLine("4. Выйти");
        Console.Write("Выбери пункт: ");
    }

    /// <summary>Выполняет выбранную команду и проверяет, доступна ли она после загрузки.</summary>
    /// <param name="command">Номер пункта меню без внешних пробелов.</param>
    /// <exception cref="FormatException">Входной CSV не соответствует ожидаемому формату.</exception>
    /// <exception cref="IOException">Входной или выходной файл недоступен.</exception>
    /// <exception cref="UnauthorizedAccessException">Нет доступа к файлу или каталогу.</exception>
    private void HandleCommand(string command)
    {
        if (command == "1")
        {
            LoadDataset();
            return;
        }

        if (dataset == null)
        {
            Console.WriteLine("Сначала загрузи CSV через пункт 1.");
            return;
        }

        switch (command)
        {
            case "2":
                view.ShowRecords(dataset.Header, dataset.SydneyRecords());
                break;
            case "2.1":
                SaveReport("Sydney_2009_2010_weatherAUS.csv", dataset.SydneyRecords());
                break;
            case "3":
                view.ShowSummary(dataset);
                break;
            case "5":
                view.ShowSunnyDays(dataset);
                break;
            case "5.1":
                string? name = ReadReportName();
                if (name != null)
                {
                    SaveReport(name, dataset.SunnyRecords());
                }

                break;
            case "6":
                view.ShowRainfall(dataset);
                break;
            case "6.1":
                SaveReport("average_rain_weatherAUS.csv", dataset.RainfallByLocation().SelectMany(group => group.Records));
                break;
            default:
                Console.WriteLine("Такого пункта нет. Выбери номер из меню.");
                break;
        }
    }

    /// <summary>Запрашивает путь и меняет активный набор после успешного чтения файла.</summary>
    /// <exception cref="FormatException">Заголовок или запись в CSV содержат ошибку.</exception>
    /// <exception cref="IOException">Файл отсутствует или недоступен.</exception>
    /// <exception cref="UnauthorizedAccessException">Нет доступа к входному файлу.</exception>
    private void LoadDataset()
    {
        Console.Write("Путь к CSV: ");
        string? path = Console.ReadLine()?.Trim().Trim('"');
        if (string.IsNullOrWhiteSpace(path))
        {
            Console.WriteLine("Путь не указан. Загрузка отменена.");
            return;
        }

        string fullPath = Path.GetFullPath(path);
        WeatherDataset loaded = reader.Read(fullPath);
        dataset = loaded;
        inputPath = fullPath;
        Console.WriteLine($"Загружено записей: {loaded.Records.Count}");
    }

    /// <summary>Запрашивает имя файла для выборки солнечных дней.</summary>
    /// <returns>Имя с расширением .csv или null, если сохранение отменено.</returns>
    private string? ReadReportName()
    {
        Console.Write("Имя файла для солнечных дней (Enter — отмена): ");
        string? name = Console.ReadLine()?.Trim();
        if (string.IsNullOrEmpty(name))
        {
            return null;
        }

        if (name is "." or ".." || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            name.Contains('/') || name.Contains('\\') || name.Contains(':'))
        {
            Console.WriteLine("Укажи имя файла без пути к каталогу.");
            return null;
        }

        string extension = Path.GetExtension(name);
        if (extension.Length == 0)
        {
            return name + ".csv";
        }

        if (!extension.Equals(".csv", StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("Укажи имя CSV-файла.");
            return null;
        }

        return name;
    }

    /// <summary>Сохраняет выборку с заголовком текущего набора и показывает путь к файлу.</summary>
    /// <param name="name">Допустимое имя CSV-файла.</param>
    /// <param name="records">Выбранные записи в порядке вывода.</param>
    /// <exception cref="IOException">Не удалось записать файл.</exception>
    /// <exception cref="UnauthorizedAccessException">Нет доступа к каталогу отчётов.</exception>
    private void SaveReport(string name, IEnumerable<WeatherRec> records)
    {
        string savedPath = writer.Write(name, dataset!.Header, records, inputPath!);
        Console.WriteLine($"Файл сохранён: {savedPath}");
    }
}
