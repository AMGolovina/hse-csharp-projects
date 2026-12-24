using System.Text;

namespace AustraliaWeather;

/// <summary>Записывает выборки в UTF-8 CSV с исходным заголовком и полями.</summary>
internal sealed class WeatherCsvWriter
{
    private readonly string outputDirectory;

    /// <summary>Запоминает каталог, в котором будут сохранены отчёты.</summary>
    /// <param name="outputDirectory">Полный путь к каталогу отчётов.</param>
    public WeatherCsvWriter(string outputDirectory)
    {
        this.outputDirectory = outputDirectory;
    }

    /// <summary>Сохраняет записи в переданном порядке и заменяет предыдущий отчёт после полной записи.</summary>
    /// <param name="fileName">Имя выходного CSV без пути к каталогу.</param>
    /// <param name="header">Исходный заголовок в порядке столбцов.</param>
    /// <param name="records">Наблюдения для вывода в нужном порядке.</param>
    /// <param name="inputPath">Полный путь к набору, который сейчас открыт.</param>
    /// <returns>Полный путь к записанному отчёту.</returns>
    /// <exception cref="IOException">Файл недоступен для записи или совпадает с текущим входным файлом.</exception>
    /// <exception cref="UnauthorizedAccessException">Нет доступа к выходному каталогу или файлу.</exception>
    public string Write(string fileName, IReadOnlyList<string> header, IEnumerable<WeatherRec> records, string inputPath)
    {
        string path = Path.Combine(outputDirectory, fileName);
        if (string.Equals(path, inputPath, StringComparison.OrdinalIgnoreCase))
        {
            throw new IOException("Нельзя перезаписать загруженный файл. Укажите другое имя отчёта.");
        }

        Directory.CreateDirectory(outputDirectory);
        string temporaryPath = Path.Combine(outputDirectory, Path.GetRandomFileName());
        FileStream output = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        try
        {
            using (output)
            {
                using StreamWriter writer = new StreamWriter(output, new UTF8Encoding(false));
                writer.WriteLine(CsvFields.FormatRecord(header));
                foreach (WeatherRec record in records)
                {
                    writer.WriteLine(CsvFields.FormatRecord(record.Fields));
                }
            }

            File.Move(temporaryPath, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporaryPath);
        }

        return path;
    }
}
