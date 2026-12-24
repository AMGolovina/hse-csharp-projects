using System.Globalization;
using System.Text;
using System.Xml.Linq;

namespace MyLib;

/// <summary>Загружает официальные курсы Банка России и выполняет пересчёт валют.</summary>
public class Integrtion
{
    private static readonly HttpClient DefaultClient = new HttpClient { Timeout = TimeSpan.FromSeconds(12) };
    private readonly HttpClient httpClient;
    private readonly Dictionary<DateTime, Dictionary<string, decimal>> dailyRates = new();

    static Integrtion()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public Integrtion() : this(DefaultClient) { }

    public Integrtion(HttpClient httpClient)
    {
        this.httpClient = httpClient;
    }

    /// <summary>Получает курс за одну единицу валюты. Один ответ ЦБ содержит все валюты на дату.</summary>
    public async Task<decimal> GetCurrencyRateAsync(string currency, DateTime date)
    {
        currency = NormalizeCurrency(currency);
        date = date.Date;
        if (currency == "RUB")
        {
            return 1m;
        }

        if (date > DateTime.Today)
        {
            throw new InvalidOperationException("Курсы для будущей даты недоступны.");
        }

        if (!dailyRates.TryGetValue(date, out var rates))
        {
            string dateText = date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
            string url = "https://www.cbr.ru/scripts/XML_daily.asp?date_req=" + Uri.EscapeDataString(dateText);
            using HttpResponseMessage response = await httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode();
            using Stream stream = await response.Content.ReadAsStreamAsync();
            XDocument document = await XDocument.LoadAsync(stream, LoadOptions.None, CancellationToken.None);
            rates = ParseRates(document, date);
            dailyRates.Add(date, rates);
        }

        if (!rates.TryGetValue(currency, out decimal rate))
        {
            throw new InvalidOperationException($"Курс {currency} на {date:yyyy-MM-dd} отсутствует в данных ЦБ.");
        }

        return rate;
    }

    /// <summary>Проверяет ответ ЦБ и делит значение курса на номинал валюты.</summary>
    private static Dictionary<string, decimal> ParseRates(XDocument document, DateTime requestedDate)
    {
        if (document.Root?.Name.LocalName != "ValCurs" ||
            !DateTime.TryParseExact((string?)document.Root.Attribute("Date"), "dd.MM.yyyy",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime actualDate) ||
            actualDate.Date > requestedDate.Date)
        {
            throw new FormatException("Ответ ЦБ не содержит курсы на запрошенную дату.");
        }

        Dictionary<string, decimal> rates = new Dictionary<string, decimal>(StringComparer.Ordinal)
        {
            ["RUB"] = 1m
        };
        CultureInfo culture = CultureInfo.GetCultureInfo("ru-RU");
        foreach (XElement entry in document.Root.Elements("Valute"))
        {
            string? code = (string?)entry.Element("CharCode");
            if (string.IsNullOrWhiteSpace(code) ||
                !decimal.TryParse((string?)entry.Element("Nominal"), NumberStyles.Number, culture, out decimal nominal) ||
                !decimal.TryParse((string?)entry.Element("Value"), NumberStyles.Number, culture, out decimal value) ||
                nominal <= 0 || value <= 0)
            {
                throw new FormatException("В ответе ЦБ содержится некорректный курс.");
            }

            rates[code] = value / nominal;
        }

        if (rates.Count == 1)
        {
            throw new FormatException("Ответ ЦБ не содержит иностранных валют.");
        }

        return rates;
    }

    public static string NormalizeCurrency(string currency)
    {
        currency = currency.Trim().ToUpperInvariant();
        if (currency.Length != 3 || currency.Any(letter => letter is < 'A' or > 'Z'))
        {
            throw new FormatException("Код валюты должен состоять из трёх латинских букв, например RUB или USD.");
        }

        return currency;
    }

    /// <summary>Получает курс новой или изменённой продажи, после чего её рублёвая сумма вычисляется автоматически.</summary>
    public async Task UpdateRateAsync(Operation operation)
    {
        operation.ExchangeRate = await GetCurrencyRateAsync(operation.Currency, operation.OperationDate);
        _ = operation.PriceRUB;
    }

    /// <summary>Заполняет только отсутствующие курсы. При недоступности сервера сохраняет уже загруженные данные.</summary>
    public async Task<int> FillMissingRatesAsync(IEnumerable<Operation> operations)
    {
        var missing = operations.Where(operation => operation.PriceRUB == null).ToList();
        foreach (Operation operation in missing)
        {
            try
            {
                await UpdateRateAsync(operation);
            }
            catch (Exception error) when (error is HttpRequestException or TaskCanceledException or System.Xml.XmlException or FormatException)
            {
                Console.WriteLine($"Не удалось получить курсы ЦБ: {error.Message}");
                break; // При сетевой ошибке не выполняем запрос для каждой оставшейся записи.
            }
            catch (InvalidOperationException error)
            {
                Console.WriteLine(error.Message);
            }
        }

        return missing.Count(operation => operation.PriceRUB == null);
    }

    /// <summary>Переводит общий объём продаж в выбранную валюту по историческим или текущим курсам.</summary>
    public async Task<decimal> ConvertTotalAsync(IEnumerable<Operation> operations, string target, bool historical)
    {
        target = NormalizeCurrency(target);
        DateTime today = DateTime.Today;
        decimal total = 0;
        foreach (Operation operation in operations)
        {
            if (operation.Currency == target)
            {
                total += operation.Price;
                continue;
            }

            if (historical && target == "RUB" && operation.PriceRUB is decimal rubles)
            {
                total += rubles;
                continue;
            }

            DateTime date = historical ? operation.OperationDate : today;
            decimal sourceRate = historical && operation.ExchangeRate is decimal saved
                ? saved : await GetCurrencyRateAsync(operation.Currency, date);
            decimal targetRate = await GetCurrencyRateAsync(target, date);
            decimal converted = operation.Price * sourceRate / targetRate;
            total += historical && target == "RUB"
                ? Math.Round(converted, 2, MidpointRounding.AwayFromZero) : converted;
        }

        return Math.Round(total, 2, MidpointRounding.AwayFromZero);
    }
}
