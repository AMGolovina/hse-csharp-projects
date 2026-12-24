using System.Text.Json.Serialization;

namespace MyLib;

/// <summary>Описывает одну продажу и рассчитывает её стоимость в исходной валюте и рублях.</summary>
public class Operation
{
    [JsonRequired]
    public int OperationId { get; set; }
    [JsonRequired]
    public DateTime OperationDate { get; set; }
    [JsonRequired]
    public int ProductId { get; set; }
    [JsonRequired]
    public string ProductCategory { get; set; } = "";
    [JsonRequired]
    public string ProductName { get; set; } = "";
    [JsonRequired]
    public int Quantity { get; set; }
    [JsonRequired]
    public decimal PricePerUnit { get; set; }
    [JsonRequired]
    public string Currency { get; set; } = "RUB";
    [JsonRequired]
    public string Region { get; set; } = "";

    /// <summary>Курс ЦБ на дату продажи в рублях за единицу иностранной валюты.</summary>
    public decimal? ExchangeRate { get; set; }

    public decimal Price => Quantity * PricePerUnit;

    public decimal? PriceRUB => Currency == "RUB"
        ? Price
        : ExchangeRate is decimal rate
            ? Math.Round(Price * rate, 2, MidpointRounding.AwayFromZero)
            : null;

    /// <summary>Копирует продажу, чтобы при ошибке редактирования сохранить старые данные.</summary>
    public Operation Copy() => (Operation)MemberwiseClone();
}
