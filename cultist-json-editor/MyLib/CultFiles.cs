using System.Text;

namespace MyLib;

/// <summary>Работает с файлами с помощью перенаправления стандартных потоков.</summary>
public class CultFiles
{
    private readonly bool restoreStandardStreams;

    public CultFiles() : this(false) { }

    public CultFiles(bool restoreStandardStreams)
    {
        this.restoreStandardStreams = restoreStandardStreams;
    }

    /// <summary>Читает данные, определяет кодировку и возвращает поток ввода после чтения.</summary>
    public List<IJSONObject> Read(string path)
    {
        TextReader previous = Console.In;
        using FileStream stream = File.OpenRead(path);
        using StreamReader reader = OpenReader(stream);
        try
        {
            Console.SetIn(reader);
            return JsonParser.ReadJson();
        }
        finally
        {
            RestoreInput(previous);
        }
    }

    /// <summary>Сохраняет JSON через временный файл, позволяя перезаписать исходный файл.</summary>
    public void Write(string path, IEnumerable<IJSONObject> cults)
    {
        string fullPath = Path.GetFullPath(path);
        string temporary = Path.Combine(Path.GetDirectoryName(fullPath)!, Path.GetRandomFileName());
        TextWriter previous = Console.Out;
        try
        {
            using (StreamWriter writer = new StreamWriter(temporary, false, new UTF8Encoding(false, true)))
            {
                try
                {
                    Console.SetOut(writer);
                    JsonParser.WriteJson(cults);
                }
                finally
                {
                    if (restoreStandardStreams && !Console.IsOutputRedirected)
                    {
                        Console.SetOut(new StreamWriter(Console.OpenStandardOutput(), Console.OutputEncoding,
                            leaveOpen: true) { AutoFlush = true });
                    }
                    else
                    {
                        Console.SetOut(previous);
                    }
                }
            }

            File.Move(temporary, fullPath, true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    /// <summary>Считывает многострочный текст, переданный из диалога консоли.</summary>
    public List<IJSONObject> ReadText(string text)
    {
        TextReader previous = Console.In;
        using StringReader reader = new StringReader(text);
        try
        {
            Console.SetIn(reader);
            return JsonParser.ReadJson();
        }
        finally
        {
            RestoreInput(previous);
        }
    }

    private void RestoreInput(TextReader previous)
    {
        if (restoreStandardStreams && !Console.IsInputRedirected)
        {
            Console.SetIn(new StreamReader(Console.OpenStandardInput(), Console.InputEncoding,
                detectEncodingFromByteOrderMarks: false, leaveOpen: true));
        }
        else
        {
            Console.SetIn(previous);
        }
    }

    /// <summary>Распознаёт UTF-8/16/32 по BOM или порядку первых байтов JSON.</summary>
    private static StreamReader OpenReader(FileStream stream)
    {
        byte[] prefix = new byte[4];
        int length = stream.Read(prefix, 0, prefix.Length);
        Encoding encoding = new UTF8Encoding(false, true);
        int offset = 0;
        if (length >= 4 && prefix[0] == 0xff && prefix[1] == 0xfe && prefix[2] == 0 && prefix[3] == 0)
        {
            encoding = new UTF32Encoding(false, true, true);
            offset = 4;
        }
        else if (length >= 4 && prefix[0] == 0 && prefix[1] == 0 && prefix[2] == 0xfe && prefix[3] == 0xff)
        {
            encoding = new UTF32Encoding(true, true, true);
            offset = 4;
        }
        else if (length >= 3 && prefix[0] == 0xef && prefix[1] == 0xbb && prefix[2] == 0xbf)
        {
            offset = 3;
        }
        else if (length >= 2 && prefix[0] == 0xff && prefix[1] == 0xfe)
        {
            encoding = new UnicodeEncoding(false, true, true);
            offset = 2;
        }
        else if (length >= 2 && prefix[0] == 0xfe && prefix[1] == 0xff)
        {
            encoding = new UnicodeEncoding(true, true, true);
            offset = 2;
        }
        else if (length >= 4 && prefix[1] == 0 && prefix[2] == 0 && prefix[3] == 0)
        {
            encoding = new UTF32Encoding(false, false, true);
        }
        else if (length >= 4 && prefix[0] == 0 && prefix[1] == 0 && prefix[2] == 0)
        {
            encoding = new UTF32Encoding(true, false, true);
        }
        else if (length >= 2 && prefix[1] == 0)
        {
            encoding = new UnicodeEncoding(false, false, true);
        }
        else if (length >= 2 && prefix[0] == 0)
        {
            encoding = new UnicodeEncoding(true, false, true);
        }

        stream.Position = offset;
        return new StreamReader(stream, encoding, false);
    }
}
