//Головина Арина Максимовна БПИ244-1 Вариант 12

using MainTask;

namespace AdditionalTask
{
    internal static class Program
    {
        public static void Main()
        {
            string workingFiles = Methods.GetWorkingFilesPath();
            ConsoleKeyInfo keyToExit;

            do // За один сеанс обрабатываем все строки входного файла.
            {
                bool isWriting = false;
                try
                {
                    string[] data = Methods.GetNoFilterDataFromFile(workingFiles);
                    if (data.Length == 0)
                    {
                        Console.WriteLine("Корректных данных в файле нет");
                    }
                    else
                    {
                        string[] results = CalculateRows(data);
                        isWriting = true;
                        string outputName = SessionFiles.SaveResults(workingFiles, results);
                        Console.WriteLine($"Данные сохранены в {outputName}.");
                    }
                }
                catch (IOException error) when (!isWriting && error is FileNotFoundException or DirectoryNotFoundException)
                {
                    Console.WriteLine("Входной Файл на диске отсутствует");
                }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException)
                {
                    Console.WriteLine(isWriting ? "Проблемы с записью данных в файл" : "Проблемы с чтением данных из файла");
                }

                Console.WriteLine("Для выхода нажмите Escape, для повтора — любую другую клавишу.");
                keyToExit = Console.ReadKey(true);
            } while (keyToExit.Key != ConsoleKey.Escape);
        }

        /// <summary>
        /// Метод для вычисления результата по каждой строке входного файла.
        /// </summary>
        private static string[] CalculateRows(string[] data)
        {
            string[] results = new string[data.Length];
            for (int i = 0; i < data.Length; i++)
            {
                int[] filterData = Methods.ConvertToIntArray(data[i]);
                results[i] = string.Empty; // Пустая строка сохраняет номер набора в выходном файле.

                if (filterData.Length == 0)
                {
                    Console.WriteLine($"Строка {i + 1}. Корректных данных в файле нет");
                }
                else if (Methods.TryCalculateValue(filterData, out double[] result))
                {
                    results[i] = Methods.FormatResult(result);
                }
                else
                {
                    Console.WriteLine($"Строка {i + 1}. Данные неверны");
                }
            }

            return results;
        }
    }
}
