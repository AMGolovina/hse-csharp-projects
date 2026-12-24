using System.Globalization;

namespace MainTask
{
    /// <summary>
    /// Класс, содержащий методы для работы с файлами и массивами.
    /// </summary>
    internal static class Methods
    {
        /// <summary>
        /// Метод для поиска папки WorkingFiles относительно проекта.
        /// </summary>
        public static string GetWorkingFilesPath()
        {
            string? directory = AppContext.BaseDirectory;
            while (directory != null)
            {
                if (File.Exists(Path.Combine(directory, "MainTask.sln")))
                {
                    return Path.Combine(directory, "WorkingFiles");
                }

                directory = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(directory));
            }

            return Path.Combine(Directory.GetCurrentDirectory(), "WorkingFiles");
        }

        /// <summary>
        /// Метод для считывания строк из входного файла.
        /// </summary>
        public static string[] GetNoFilterDataFromFile(string workingFiles)
        {
            return File.ReadAllLines(Path.Combine(workingFiles, "input.txt"));
        }

        /// <summary>
        /// Метод для перевода строки в массив целых чисел под квадратным корнем.
        /// </summary>
        public static int[] ConvertToIntArray(string line)
        {
            string[] elements = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            int[] intArray = new int[elements.Length];
            int cnt = 0; // Количество корректных значений.

            for (int i = 0; i < elements.Length; i++)
            {
                if (int.TryParse(elements[i], out int number) && number >= 0)
                {
                    intArray[cnt] = number;
                    cnt++;
                }
            }

            Array.Resize(ref intArray, cnt);
            return intArray;
        }

        /// <summary>
        /// Метод для вычисления N значений по формуле.
        /// </summary>
        public static bool TryCalculateValue(int[] ints, out double[] result)
        {
            result = new double[ints.Length];
            double previous = 1.0; // T0 используется только как начальное значение.

            for (int i = 0; i < ints.Length; i++)
            {
                if (previous == 0)
                {
                    return false; // Следующее значение нельзя вычислить из-за деления на ноль.
                }

                result[i] = Math.Sqrt(ints[i]) / previous;
                if (!double.IsFinite(result[i]))
                {
                    return false;
                }

                previous = result[i];
            }

            return true;
        }

        /// <summary>
        /// Метод для формирования строки результата с четырьмя знаками после точки.
        /// </summary>
        public static string FormatResult(double[] result)
        {
            string[] elements = new string[result.Length];
            for (int i = 0; i < result.Length; i++)
            {
                elements[i] = result[i].ToString("F4", CultureInfo.InvariantCulture);
            }

            return string.Join(":", elements);
        }

        /// <summary>
        /// Метод для сохранения результата в output.txt.
        /// </summary>
        public static void GetDataOutputFile(string workingFiles, double[] result)
        {
            File.WriteAllText(Path.Combine(workingFiles, "output.txt"), FormatResult(result));
        }
    }
}
