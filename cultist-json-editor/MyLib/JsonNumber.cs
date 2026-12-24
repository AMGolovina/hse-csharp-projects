namespace MyLib;

/// <summary>Хранит запись числа без округления и потери цифр при сериализации.</summary>
internal sealed record JsonNumber(string Text)
{
    public JsonNumber() : this("0") { }
}
