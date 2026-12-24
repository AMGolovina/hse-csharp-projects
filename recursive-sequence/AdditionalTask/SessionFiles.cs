using System.Globalization;
using Microsoft.Win32.SafeHandles;

namespace AdditionalTask
{
    /// <summary>
    /// Класс для сохранения результатов сеанса и номера последнего файла.
    /// </summary>
    internal static class SessionFiles
    {
        public static string SaveResults(string workingFiles, string[] results)
        {
            using SafeFileHandle fileLock = LockSessionFiles(Path.Combine(workingFiles, "config.lock"));
            string configPath = Path.Combine(workingFiles, "config.txt");
            long number = GetLastNumber(configPath);
            string outputName;
            string outputPath;

            do // Проверяем, сохранился ли результат до обновления config.txt.
            {
                if (number == long.MaxValue)
                {
                    throw new IOException("Закончились номера выходных файлов.");
                }

                number++;
                outputName = $"output-{number.ToString(CultureInfo.InvariantCulture)}.txt";
                outputPath = Path.Combine(workingFiles, outputName);
            } while (File.Exists(outputPath));

            // Переименовываем только полностью записанные файлы.
            string outputTemp = outputPath + ".tmp";
            string configTemp = configPath + ".tmp";
            try
            {
                File.WriteAllLines(outputTemp, results);
                File.WriteAllText(configTemp, number.ToString(CultureInfo.InvariantCulture));
                File.Move(outputTemp, outputPath);
                File.Move(configTemp, configPath, true);
            }
            finally
            {
                File.Delete(outputTemp);
                File.Delete(configTemp);
            }

            return outputName;
        }

        private static SafeFileHandle LockSessionFiles(string lockPath)
        {
            for (int attempt = 0; ; attempt++)
            {
                try
                {
                    return File.OpenHandle(lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
                }
                catch (IOException) when (attempt < 20 && File.Exists(lockPath))
                {
                    Thread.Sleep(50); // Даём другому сеансу закончить запись.
                }
            }
        }

        private static long GetLastNumber(string configPath)
        {
            if (File.Exists(configPath) &&
                long.TryParse(File.ReadAllText(configPath), NumberStyles.None, CultureInfo.InvariantCulture, out long number))
            {
                return number;
            }

            return 0;
        }
    }
}
