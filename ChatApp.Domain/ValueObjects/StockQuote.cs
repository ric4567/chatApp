namespace ChatApp.Domain.ValueObjects;

public class StockQuote
{
    public string Symbol { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public DateTime Date { get; set; }
    public TimeSpan Time { get; set; }
    public decimal Open { get; set; }
    public decimal High { get; set; }
    public decimal Low { get; set; }
    public long Volume { get; set; }

    public string FormatMessage()
    {
        return $"{Symbol.ToUpper()} quote is ${Price:F2} per share";
    }
}