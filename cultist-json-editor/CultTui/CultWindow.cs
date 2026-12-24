using MyLib;
using Terminal.Gui;

namespace CultTui;

/// <summary>Главное окно: список культов, сведения о выбранном объекте и меню операций.</summary>
internal sealed class CultWindow : Window
{
    private readonly CultCollection collection = new CultCollection();
    private readonly CultFiles files = new CultFiles();
    private readonly ListView records = new ListView();
    private readonly TextView details = new TextView { ReadOnly = true, WordWrap = true };
    private readonly Label status = new Label("");

    public CultWindow() : base("Культы — Ctrl+Q для выхода")
    {
        X = 0;
        Y = 0;
        Width = Dim.Fill();
        Height = Dim.Fill();
        MenuBar menu = new MenuBar(new[]
        {
            new MenuBarItem("_Файл", new[]
            {
                new MenuItem("_Открыть", "Загрузить новый набор", () => RunAction(() => Load(false))),
                new MenuItem("_Догрузить", "Добавить или заменить по id", () => RunAction(() => Load(true))),
                new MenuItem("_Вставить JSON", "Ввод из текста", () => RunAction(Paste)),
                new MenuItem("_Сохранить", "Записать JSON", () => RunAction(Save)),
                new MenuItem("_Слияние", "Объединить два файла", () => RunAction(Merge)),
                new MenuItem("_Выход", "Ctrl+Q", () => Application.RequestStop())
            }),
            new MenuBarItem("_Данные", new[]
            {
                new MenuItem("_Фильтр", "", () => RunAction(Filter)),
                new MenuItem("_Сортировка", "", () => RunAction(Sort)),
                new MenuItem("_Редактировать", "Создать или изменить", () => RunAction(Edit)),
                new MenuItem("_Удалить", "", () => RunAction(Delete))
            })
        });

        FrameView listFrame = new FrameView("Культы") { X = 0, Y = 1, Width = Dim.Percent(35), Height = Dim.Fill(2) };
        FrameView detailFrame = new FrameView("Все поля") { X = Pos.Right(listFrame), Y = 1, Width = Dim.Fill(), Height = Dim.Fill(2) };
        records.Width = Dim.Fill();
        records.Height = Dim.Fill();
        records.SelectedItemChanged += _ => ShowDetails();
        details.Width = Dim.Fill();
        details.Height = Dim.Fill();
        listFrame.Add(records);
        detailFrame.Add(details);
        status.Y = Pos.AnchorEnd(1);
        status.Width = Dim.Fill();
        Add(menu, listFrame, detailFrame, status);
        RefreshList();
    }

    private void RunAction(Action action)
    {
        try
        {
            action();
            RefreshList();
        }
        catch (OperationCanceledException) { }
        catch (FormatException error) { MessageBox.ErrorQuery("Некорректный JSON", error.Message, "OK"); }
        catch (ArgumentException error) { MessageBox.ErrorQuery("Некорректные данные", error.Message, "OK"); }
        catch (IOException error) { MessageBox.ErrorQuery("Ошибка файла", error.Message, "OK"); }
        catch (UnauthorizedAccessException error) { MessageBox.ErrorQuery("Нет доступа", error.Message, "OK"); }
        catch (NotSupportedException error) { MessageBox.ErrorQuery("Ошибка пути", error.Message, "OK"); }
    }

    private void RefreshList()
    {
        records.SetSource(collection.Records.Select(cult => cult.GetField("id") + " — " + cult.GetField("label")).ToList());
        status.Text = $"Записей: {collection.Records.Count}. F9 — меню, стрелки — выбор.";
        ShowDetails();
    }

    private void ShowDetails()
    {
        int index = records.SelectedItem;
        details.Text = index >= 0 && index < collection.Records.Count
            ? Display(collection.Records[index])
            : "";
    }

    /// <summary>Представляет все поля, включая вложенные значения, в отдельной области окна.</summary>
    private static string Display(IJSONObject cult)
    {
        return string.Join("\n\n", cult.GetAllFields().Select(field => field + ":\n" + cult.GetField(field)));
    }

    private string? OpenPath(string title)
    {
        using OpenDialog dialog = new OpenDialog(title, "Выберите файл. Можно перемещаться по папкам.")
        {
            AllowsMultipleSelection = false
        };
        Application.Run(dialog);
        return dialog.Canceled ? null : (dialog.FilePaths.FirstOrDefault()?.ToString() ?? dialog.FilePath?.ToString());
    }

    private string? SavePath()
    {
        using SaveDialog dialog = new SaveDialog("Сохранение", "Введите имя файла или выберите существующий файл.");
        Application.Run(dialog);
        return dialog.Canceled ? null : dialog.FilePath?.ToString();
    }

    private void Load(bool add)
    {
        string? path = OpenPath(add ? "Дозагрузка" : "Загрузка данных");
        if (path == null)
        {
            return;
        }

        List<IJSONObject> loaded = Work("Чтение файла", () => files.Read(path));
        if (add)
        {
            collection.Add(loaded);
        }
        else
        {
            collection.Replace(loaded);
        }
    }

    private void Paste()
    {
        string? text = AskText("Ввод JSON", "", multiline: true);
        if (text == null)
        {
            return;
        }

        List<IJSONObject> loaded = Work("Обработка данных", () => files.ReadText(text));
        int choice = MessageBox.Query("Коллекция", "Заменить текущие данные или догрузить?", "Заменить", "Догрузить", "Отмена");
        if (choice == 0)
        {
            collection.Replace(loaded);
        }
        else if (choice == 1)
        {
            collection.Add(loaded);
        }
    }

    private void Save()
    {
        string? path = SavePath();
        if (path != null)
        {
            Work("Запись файла", () =>
            {
                files.Write(path, collection.Records);
                return true;
            });
        }
    }

    private void Filter()
    {
        string? field = ChooseItem("Поле для фильтрации", collection.ScalarFields());
        if (field == null)
        {
            return;
        }

        string[] values = collection.Values(field);
        if (values.Length == 0)
        {
            return;
        }

        using Dialog dialog = new Dialog($"Фильтрация: {field}", 70, 18);
        ListView list = new ListView(values.ToList())
        {
            Width = Dim.Fill(), Height = Dim.Fill(2), AllowsMarking = true, AllowsMultipleSelection = true
        };
        Button apply = new Button("Применить");
        apply.Clicked += () =>
        {
            List<string> selected = new List<string>();
            for (int i = 0; i < values.Length; i++)
            {
                if (list.Source.IsMarked(i))
                {
                    selected.Add(values[i]);
                }
            }

            collection.Filter(field, selected);
            Application.RequestStop(dialog);
        };
        dialog.Add(list);
        dialog.AddButton(apply);
        Application.Run(dialog);
    }

    private void Sort()
    {
        string? field = ChooseItem("Поле для сортировки", collection.ScalarFields());
        if (field == null)
        {
            return;
        }

        int direction = MessageBox.Query($"Сортировка: {field}", "Выберите направление.", "Возрастание", "Убывание", "Отмена");
        if (direction is 0 or 1)
        {
            collection.Sort(field, direction == 0);
        }
    }

    private void Edit()
    {
        string initialId = records.SelectedItem >= 0 && records.SelectedItem < collection.Records.Count
            ? collection.Records[records.SelectedItem].GetField("id") ?? "" : "";
        string? id = AskText("ID культа для редактирования или создания", initialId, false)?.Trim();
        if (string.IsNullOrEmpty(id))
        {
            return;
        }

        IJSONObject cult = collection.GetForEdit(id);
        string? text = AskText("Редактирование JSON", JsonParser.ToJson(new[] { cult }), true);
        if (text != null)
        {
            List<IJSONObject> edited = JsonParser.Parse(text);
            if (edited.Count != 1 || edited[0].GetField("id") != id)
            {
                throw new FormatException("Нужен один культ с указанным id.");
            }

            collection.Add(edited);
        }
    }

    private void Delete()
    {
        string initialId = records.SelectedItem >= 0 && records.SelectedItem < collection.Records.Count
            ? collection.Records[records.SelectedItem].GetField("id") ?? "" : "";
        string? id = AskText("ID удаляемого культа", initialId, false)?.Trim();
        if (!string.IsNullOrEmpty(id) && !collection.Delete(id))
        {
            MessageBox.Query("Удаление", "Культ не найден.", "OK");
        }
    }

    /// <summary>Сначала показывает конфликтующие записи в двух панелях, затем объединяет выбранные версии.</summary>
    private void Merge()
    {
        string? firstPath = OpenPath("Первый файл");
        if (firstPath == null) return;
        string? secondPath = OpenPath("Второй файл");
        if (secondPath == null) return;

        CultCollection first = new CultCollection();
        CultCollection second = new CultCollection();
        first.Replace(Work("Чтение первого файла", () => files.Read(firstPath)));
        second.Replace(Work("Чтение второго файла", () => files.Read(secondPath)));
        Dictionary<string, IJSONObject> selections = new Dictionary<string, IJSONObject>();
        foreach (IJSONObject candidate in second.Records)
        {
            string? id = candidate.GetField("id");
            IJSONObject? original = string.IsNullOrEmpty(id) ? null : first.Find(id);
            if (original != null && id != null)
            {
                selections[id] = CompareVersions(original, candidate) ?? throw new OperationCanceledException();
            }
        }

        List<IJSONObject> merged = Work("Слияние данных", () => collection.Merge(first.Records, second.Records,
            (a, b) => selections[a.GetField("id")!]));
        string? destination = SavePath();
        if (destination == null)
        {
            return;
        }

        Work("Запись объединённого файла", () =>
        {
            files.Write(destination, merged);
            return true;
        });
        collection.Replace(merged);
    }

    private static IJSONObject? CompareVersions(IJSONObject first, IJSONObject second)
    {
        using Dialog dialog = new Dialog($"Конфликт: {first.GetField("id")}", 0, 0)
        {
            Width = Dim.Percent(95), Height = Dim.Percent(90)
        };
        FrameView left = new FrameView("Файл 1") { Width = Dim.Percent(50), Height = Dim.Fill(2) };
        FrameView right = new FrameView("Файл 2") { X = Pos.Right(left), Width = Dim.Fill(), Height = Dim.Fill(2) };
        left.Add(new TextView { Text = Display(first), Width = Dim.Fill(), Height = Dim.Fill(), ReadOnly = true, WordWrap = true });
        right.Add(new TextView { Text = Display(second), Width = Dim.Fill(), Height = Dim.Fill(), ReadOnly = true, WordWrap = true });
        IJSONObject? selected = null;
        Button one = new Button("Файл 1");
        Button two = new Button("Файл 2");
        one.Clicked += () => { selected = first; Application.RequestStop(dialog); };
        two.Clicked += () => { selected = second; Application.RequestStop(dialog); };
        dialog.Add(left, right);
        dialog.AddButton(one);
        dialog.AddButton(two);
        Application.Run(dialog);
        return selected;
    }

    private static string? ChooseItem(string title, string[] items)
    {
        if (items.Length == 0)
        {
            MessageBox.Query("Нет данных", "Сначала загрузите набор.", "OK");
            return null;
        }

        using Dialog dialog = new Dialog(title, 55, 16);
        ListView list = new ListView(items.ToList()) { Width = Dim.Fill(), Height = Dim.Fill(2) };
        Button ok = new Button("Выбрать");
        string? result = null;
        ok.Clicked += () => { result = items[list.SelectedItem]; Application.RequestStop(dialog); };
        dialog.Add(list);
        dialog.AddButton(ok);
        Application.Run(dialog);
        return result;
    }

    private static string? AskText(string title, string initial, bool multiline)
    {
        using Dialog dialog = new Dialog(title, 70, multiline ? 20 : 6);
        TextView editor = new TextView { Text = initial, Width = Dim.Fill(), Height = Dim.Fill(2), WordWrap = true };
        TextField field = new TextField(initial) { Width = Dim.Fill() };
        Button ok = new Button("OK");
        string? result = null;
        ok.Clicked += () =>
        {
            result = (multiline ? editor.Text : field.Text).ToString();
            Application.RequestStop(dialog);
        };
        dialog.Add(multiline ? editor : field);
        dialog.AddButton(ok);
        Application.Run(dialog);
        return result;
    }

    /// <summary>Показывает индикатор до завершения фоновой операции чтения, записи или слияния.</summary>
    private static T Work<T>(string title, Func<T> operation)
    {
        using Dialog dialog = new Dialog(title, 45, 6);
        ProgressBar progress = new ProgressBar { X = 1, Y = 1, Width = Dim.Fill(1) };
        dialog.Add(progress);
        Task<T> task = Task.Run(operation);
        object timer = Application.MainLoop.AddTimeout(TimeSpan.FromMilliseconds(80), _ =>
        {
            if (task.IsCompleted)
            {
                Application.RequestStop(dialog);
                return false;
            }

            progress.Pulse();
            return true;
        });
        try
        {
            Application.Run(dialog);
            return task.GetAwaiter().GetResult();
        }
        finally
        {
            Application.MainLoop.RemoveTimeout(timer);
        }
    }
}
