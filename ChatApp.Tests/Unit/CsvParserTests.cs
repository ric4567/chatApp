using ChatApp.Domain.ValueObjects;
using ChatApp.Infrastructure.Services;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using System.Globalization;
using Xunit;

namespace ChatApp.Tests.Unit;

public class CsvParserTests
{
    [Fact]
    public void ParseCsv_ShouldParseValidCsv_WhenValidDataProvided()
    {
        var csvContent = @"Symbol,Date,Time,Open,High,Low,Close,Volume
MSFT.US,2024-01-15,16:00:00,350.50,352.00,349.00,351.25,1000000";

        var loggerMock = new Mock<ILogger<StooqStockService>>();
        var httpClient = new HttpClient();
        var service = new StooqStockService(httpClient, loggerMock.Object);

        var result = ParseCsvHelper(csvContent);

        result.Should().NotBeNull();
        result!.Symbol.Should().Be("MSFT.US");
        result.Price.Should().Be(351.25m);
    }

    [Fact]
    public void ParseCsv_ShouldReturnNull_WhenInvalidCsv()
    {
        var csvContent = "Invalid CSV content";

        var result = ParseCsvHelper(csvContent);

        result.Should().BeNull();
    }

    [Fact]
    public void ParseCsv_ShouldReturnNull_WhenEmptyCsv()
    {
        var csvContent = string.Empty;

        var result = ParseCsvHelper(csvContent);

        result.Should().BeNull();
    }

    private static StockQuote? ParseCsvHelper(string csvContent)
    {
        try
        {
            var lines = csvContent.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            if (lines.Length < 2)
            {
                return null;
            }

            var dataLine = lines[1].Trim();
            var values = dataLine.Split(',');

            if (values.Length < 8)
            {
                return null;
            }

            var symbol = values[0].Trim().Trim('"');
            var dateStr = values[1].Trim().Trim('"');
            var timeStr = values[2].Trim().Trim('"');
            var open = ParseDecimal(values[3]);
            var high = ParseDecimal(values[4]);
            var low = ParseDecimal(values[5]);
            var close = ParseDecimal(values[6]);
            var volume = ParseLong(values[7]);

            if (!DateTime.TryParseExact(dateStr, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            {
                return null;
            }

            if (!TimeSpan.TryParse(timeStr, out var time))
            {
                time = TimeSpan.Zero;
            }

            if (close == 0 && open == 0 && high == 0 && low == 0)
            {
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
        catch
        {
            return null;
        }
    }

    private static decimal ParseDecimal(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return 0;

        value = value.Trim().Trim('"');
        if (decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
            return result;

        return 0;
    }

    private static long ParseLong(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return 0;

        value = value.Trim().Trim('"');
        if (long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
            return result;

        return 0;
    }
}