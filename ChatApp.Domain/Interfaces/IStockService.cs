using ChatApp.Domain.ValueObjects;

namespace ChatApp.Domain.Interfaces;

public interface IStockService
{
    Task<StockQuote?> GetStockQuoteAsync(string stockCode, CancellationToken cancellationToken = default);
}