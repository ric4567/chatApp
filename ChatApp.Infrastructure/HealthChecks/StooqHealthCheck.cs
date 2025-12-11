using ChatApp.Domain.Interfaces;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;

namespace ChatApp.Infrastructure.HealthChecks;

public class StooqHealthCheck : IHealthCheck
{
    private readonly IStockService _stockService;
    private readonly ILogger<StooqHealthCheck> _logger;

    public StooqHealthCheck(IStockService stockService, ILogger<StooqHealthCheck> logger)
    {
        _stockService = stockService;
        _logger = logger;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _stockService.GetStockQuoteAsync("AAPL.US", cancellationToken);

            if (result != null)
            {
                return HealthCheckResult.Healthy("Stooq API is available");
            }

            return HealthCheckResult.Degraded("Stooq API responded but returned no data");
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "Stooq API health check failed: HTTP error");
            return HealthCheckResult.Unhealthy("Stooq API is unavailable", ex);
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogWarning(ex, "Stooq API health check failed: Timeout");
            return HealthCheckResult.Unhealthy("Stooq API request timed out", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Stooq API health check failed: Unexpected error");
            return HealthCheckResult.Unhealthy("Stooq API check failed", ex);
        }
    }
}