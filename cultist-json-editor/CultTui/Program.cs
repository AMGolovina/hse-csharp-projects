// Головина Арина Максимовна, группа БПИ244-1, вариант 3.

using Terminal.Gui;

namespace CultTui;

/// <summary>Запускает дополнительную задачу в текстовом интерфейсе Terminal.Gui.</summary>
internal static class Program
{
    static void Main()
    {
        Application.Init();
        try
        {
            using CultWindow window = new CultWindow();
            Application.Top.Add(window);
            Application.Run();
        }
        finally
        {
            Application.Shutdown();
        }
    }
}
