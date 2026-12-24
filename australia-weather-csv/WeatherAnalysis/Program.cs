// Головина Арина Максимовна, группа БПИ244-1, вариант 17.

namespace AustraliaWeather;

/// <summary>Точка входа в консольную программу.</summary>
internal static class Program
{
    /// <summary>Запускает меню анализа метеоданных.</summary>
    public static void Main()
    {
        WeatherMenu menu = new WeatherMenu();
        menu.Run();
    }
}
