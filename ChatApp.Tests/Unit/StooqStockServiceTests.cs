using ChatApp.Infrastructure.Services;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.Protected;
using System.Net;
using Xunit;

namespace ChatApp.Tests.Unit;

public class StooqStockServiceTests
{
    private readonly Mock<ILogger<StooqStockService>> _loggerMock;
    private readonly Mock<HttpMessageHandler> _httpMessageHandlerMock;
    private readonly HttpClient _httpClient;
    private readonly StooqStockService _service;

    public StooqStockServiceTests()
    {
        _loggerMock = new Mock<ILogger<StooqStockService>>();
        _httpMessageHandlerMock = new Mock<HttpMessageHandler>();
        _httpClient = new HttpClient(_httpMessageHandlerMock.Object)
        {
            BaseAddress = new Uri("https://stooq.com/")
        };
        _service = new StooqStockService(_httpClient, _loggerMock.Object);
    }

    [Fact]
    public async Task GetStockQuoteAsync_ShouldReturnStockQuote_WhenValidCsvResponse()
    {
        var stockCode = "MSFT.US";
        var csvContent = @"Symbol,Date,Time,Open,High,Low,Close,Volume
MSFT.US,2024-01-15,16:00:00,350.50,352.00,349.00,351.25,1000000";

        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(csvContent)
        };

        _httpMessageHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        var result = await _service.GetStockQuoteAsync(stockCode);

        result.Should().NotBeNull();
        result!.Symbol.Should().Be("MSFT.US");
        result.Price.Should().Be(351.25m);
        result.Open.Should().Be(350.50m);
        result.High.Should().Be(352.00m);
        result.Low.Should().Be(349.00m);
        result.Volume.Should().Be(1000000L);
    }

    [Fact]
    public async Task GetStockQuoteAsync_ShouldReturnNull_WhenEmptyResponse()
    {
        var stockCode = "INVALID";
        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(string.Empty)
        };

        _httpMessageHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        var result = await _service.GetStockQuoteAsync(stockCode);

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetStockQuoteAsync_ShouldReturnNull_WhenInvalidCsvFormat()
    {
        var stockCode = "INVALID";
        var csvContent = "Invalid CSV content";

        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(csvContent)
        };

        _httpMessageHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        var result = await _service.GetStockQuoteAsync(stockCode);

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetStockQuoteAsync_ShouldReturnNull_WhenAllPricesAreZero()
    {
        var stockCode = "INVALID";
        var csvContent = @"Symbol,Date,Time,Open,High,Low,Close,Volume
INVALID,2024-01-15,16:00:00,0,0,0,0,0";

        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(csvContent)
        };

        _httpMessageHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        var result = await _service.GetStockQuoteAsync(stockCode);

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetStockQuoteAsync_ShouldThrowHttpRequestException_WhenHttpError()
    {
        var stockCode = "MSFT.US";

        _httpMessageHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("Network error"));

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            _service.GetStockQuoteAsync(stockCode));
    }

    [Fact]
    public async Task GetStockQuoteAsync_ShouldHandleNDValues_WhenDateIsND()
    {
        var stockCode = "MSFT.US";
        var csvContent = @"Symbol,Date,Time,Open,High,Low,Close,Volume
MSFT.US,N/D,16:00:00,350.50,352.00,349.00,351.25,1000000";

        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(csvContent)
        };

        _httpMessageHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        var result = await _service.GetStockQuoteAsync(stockCode);

        result.Should().NotBeNull();
        result!.Date.Should().BeCloseTo(DateTime.UtcNow.Date, TimeSpan.FromDays(1));
    }

    [Fact]
    public async Task GetStockQuoteAsync_ShouldHandleQuotedValues_WhenCsvHasQuotes()
    {
        var stockCode = "MSFT.US";
        var csvContent = @"""Symbol"",""Date"",""Time"",""Open"",""High"",""Low"",""Close"",""Volume""
""MSFT.US"",""2024-01-15"",""16:00:00"",""350.50"",""352.00"",""349.00"",""351.25"",""1000000""";

        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(csvContent)
        };

        _httpMessageHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        var result = await _service.GetStockQuoteAsync(stockCode);

        result.Should().NotBeNull();
        result!.Symbol.Should().Be("MSFT.US");
        result.Price.Should().Be(351.25m);
    }

    [Fact]
    public async Task GetStockQuoteAsync_ShouldConvertStockCodeToUpperCase()
    {
        var stockCode = "msft.us";
        var csvContent = @"Symbol,Date,Time,Open,High,Low,Close,Volume
MSFT.US,2024-01-15,16:00:00,350.50,352.00,349.00,351.25,1000000";

        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(csvContent)
        };

        _httpMessageHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.ToString().Contains("MSFT.US")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        var result = await _service.GetStockQuoteAsync(stockCode);

        result.Should().NotBeNull();
    }
}