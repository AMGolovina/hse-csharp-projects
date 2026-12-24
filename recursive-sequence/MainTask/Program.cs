//Головина Арина Максимовна БПИ244-1 Вариант 12

namespace MainTask
{
    internal static class Program
    {
        public static void Main()
        {
            string workingFiles = Methods.GetWorkingFilesPath();
            ConsoleKeyInfo keyToExit; // Переменная для сохранения клавиши выхода.

            do // Цикл повторения решения.
            {
                bool isWriting = false; // Показывает, на каком этапе произошла ошибка.
                try
                {
                    string[] data = Methods.GetNoFilterDataFromFile(workingFiles);
                    int[] filterData = data.Length == 0 ? Array.Empty<int>() : Methods.ConvertToIntArray(data[0]);

                    if (filterData.Length == 0)
                    {
                        Console.WriteLine("Корректных данных в файле нет");
                    }
                    else if (!Methods.TryCalculateValue(filterData, out double[] result))
                    {
                        Console.WriteLine("Данные неверны");
                    }
                    else
                    {
                        isWriting = true;
                        Methods.GetDataOutputFile(workingFiles, result);
                        Console.WriteLine("Данные сохранены в output.txt.");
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
    }
}
