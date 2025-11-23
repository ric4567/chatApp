using ChatApp.Domain.Interfaces;
using ChatApp.Domain.ValueObjects;
using Microsoft.Extensions.Logging;
using System.Globalization;

namespace ChatApp.Infrastructure.Services;

public class StooqStockService : IStockService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<StooqStockService> _logger;
    private const string StooqApiUrl = "https://stooq.com/q/l/?s={0}&f=sd2t2ohlcv&h&e=csv";

    public StooqStockService(HttpClient httpClient, ILogger<StooqStockService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<StockQuote?> GetStockQuoteAsync(string stockCode, CancellationToken cancellationToken = default)
    {
        try
        {
            var url = string.Format(StooqApiUrl, stockCode.ToUpper());
            _logger.LogInformation("Fetching stock quote for {StockCode} from Stooq", stockCode);

            var response = await _httpClient.GetAsync(url, cancellationToken);
            response.EnsureSuccessStatusCode();

            var csvContent = await response.Content.ReadAsStringAsync(cancellationToken);

            if (string.IsNullOrWhiteSpace(csvContent))
            {
                _logger.LogWarning("Empty response from Stooq for {StockCode}", stockCode);
                return null;
            }

            _logger.LogDebug("Raw CSV response for {StockCode}: {CsvContent}", stockCode, csvContent);

            var quote = ParseCsv(csvContent, stockCode, _logger);
            if (quote == null)
            {
                _logger.LogWarning("Failed to parse CSV response for {StockCode}. CSV content: {CsvContent}", stockCode, csvContent);
            }

            return quote;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP error fetching stock quote for {StockCode}", stockCode);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching stock quote for {StockCode}", stockCode);
            throw;
        }
    }

    private static StockQuote? ParseCsv(string csvContent, string stockCode, ILogger logger)
    {
        try
        {
            var lines = csvContent.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            logger.LogDebug("Parsing CSV for {StockCode}: {LineCount} lines", stockCode, lines.Length);

            if (lines.Length < 2)
            {
                logger.LogWarning("CSV has less than 2 lines for {StockCode}. Lines: {Lines}", stockCode, lines.Length);
                return null;
            }

            var dataLine = lines[1].Trim();
            logger.LogDebug("Data line for {StockCode}: {DataLine}", stockCode, dataLine);

            var values = ParseCsvLine(dataLine);
            logger.LogDebug("Parsed {Count} values for {StockCode}", values.Count, stockCode);

            if (values.Count < 8)
            {
                logger.LogWarning("CSV has less than 8 values for {StockCode}. Values count: {Count}", stockCode, values.Count);
                return null;
            }

            var symbol = values[0].Trim().Trim('"');
            var dateStr = values[1].Trim().Trim('"');
            var timeStr = values[2].Trim().Trim('"');
            var open = ParseDecimal(values.Count > 3 ? values[3] : "");
            var high = ParseDecimal(values.Count > 4 ? values[4] : "");
            var low = ParseDecimal(values.Count > 5 ? values[5] : "");
            var close = ParseDecimal(values.Count > 6 ? values[6] : "");
            var volume = ParseLong(values.Count > 7 ? values[7] : "");

            logger.LogDebug("Parsed values for {StockCode}: Symbol={Symbol}, Date={Date}, Close={Close}, Open={Open}, High={High}, Low={Low}",
                stockCode, symbol, dateStr, close, open, high, low);

            DateTime date;
            if (dateStr.Equals("N/D", StringComparison.OrdinalIgnoreCase))
            {
                logger.LogDebug("Date is N/D for {StockCode}, using current date", stockCode);
                date = DateTime.UtcNow.Date;
            }
            else if (!DateTime.TryParseExact(dateStr, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
            {
                if (!DateTime.TryParse(dateStr, CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
                {
                    logger.LogWarning("Failed to parse date '{DateStr}' for {StockCode}", dateStr, stockCode);
                    return null;
                }
            }

            if (!TimeSpan.TryParse(timeStr, out var time))
            {
                logger.LogDebug("Failed to parse time '{TimeStr}' for {StockCode}, using TimeSpan.Zero", timeStr, stockCode);
                time = TimeSpan.Zero;
            }

            if (close == 0 && open == 0 && high == 0 && low == 0)
            {
                logger.LogWarning("All price values are zero for {StockCode} - invalid stock code or no data", stockCode);
                return null;
            }

            return new StockQuote
            {
                Symbol = symbol,
                Price = close,
                Date = date,
                Time = time,
                Open = open,
                High = high,
                Low = low,
                Volume = volume
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Exception parsing CSV for {StockCode}", stockCode);
            return null;
        }
    }

    private static List<string> ParseCsvLine(string line)
    {
        var values = new List<string>();
        var currentValue = new System.Text.StringBuilder();
        bool insideQuotes = false;

        foreach (var c in line)
        {
            if (c == '"')
            {
                insideQuotes = !insideQuotes;
                currentValue.Append(c);
            }
            else if (c == ',' && !insideQuotes)
            {
                values.Add(currentValue.ToString());
                currentValue.Clear();
            }
            else
            {
                currentValue.Append(c);
            }
        }

        if (currentValue.Length > 0 || line.EndsWith(','))
        {
            values.Add(currentValue.ToString());
        }

        return values;
    }

    private static decimal ParseDecimal(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return 0;

        value = value.Trim().Trim('"');

        if (value.Equals("N/D", StringComparison.OrdinalIgnoreCase))
            return 0;

        if (decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
            return result;

        return 0;
    }

    private static long ParseLong(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return 0;

        value = value.Trim().Trim('"');

        if (value.Equals("N/D", StringComparison.OrdinalIgnoreCase))
            return 0;

        if (long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
            return result;

        return 0;
    }
}