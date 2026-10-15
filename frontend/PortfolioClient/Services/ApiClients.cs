using System.Net.Http.Json;
using PortfolioAnalyzer.Shared;

namespace PortfolioClient.Services;

// Typed HTTP clients handle REST requests.
// SignalR (PriceStreamService) is reserved for the live update.

public interface IPortfolioApiClient
{
    Task<PortfolioSummaryDto?> GetSummaryAsync();
}

public class PortfolioApiClient : IPortfolioApiClient
{
    private readonly HttpClient _http;
    public PortfolioApiClient(HttpClient http) => _http = http;

    public Task<PortfolioSummaryDto?> GetSummaryAsync() =>
        _http.GetFromJsonAsync<PortfolioSummaryDto>("api/portfolio/summary");
}

public interface ISecurityApiClient
{
    Task<List<SecurityDto>> GetSecuritiesAsync();
    Task<List<PriceBarDto>> GetPriceHistoryAsync(string ticker, int days = 180);
}

public class SecurityApiClient : ISecurityApiClient
{
    private readonly HttpClient _http;
    public SecurityApiClient(HttpClient http) => _http = http;

    public async Task<List<SecurityDto>> GetSecuritiesAsync() =>
        await _http.GetFromJsonAsync<List<SecurityDto>>("api/securities") ?? new();

    public async Task<List<PriceBarDto>> GetPriceHistoryAsync(string ticker, int days = 180) =>
        await _http.GetFromJsonAsync<List<PriceBarDto>>($"api/securities/{ticker}/prices?days={days}") ?? new();
}

public interface ITransactionApiClient
{
    Task<List<TransactionDto>> GetTransactionsAsync();
    Task<(bool Success, string? Error, TransactionDto? Transaction)> CreateTransactionAsync(CreateTransactionDto dto);
}

public class TransactionApiClient : ITransactionApiClient
{
    private readonly HttpClient _http;
    public TransactionApiClient(HttpClient http) => _http = http;

    public async Task<List<TransactionDto>> GetTransactionsAsync() =>
        await _http.GetFromJsonAsync<List<TransactionDto>>("api/transactions") ?? new();

    public async Task<(bool Success, string? Error, TransactionDto? Transaction)> CreateTransactionAsync(CreateTransactionDto dto)
    {
        var response = await _http.PostAsJsonAsync("api/transactions", dto);
        if (response.IsSuccessStatusCode)
        {
            var transaction = await response.Content.ReadFromJsonAsync<TransactionDto>();
            return (true, null, transaction);
        }

        var errorBody = await response.Content.ReadFromJsonAsync<Dictionary<string, string>>();
        return (false, errorBody?.GetValueOrDefault("error") ?? "Failed to save transaction.", null);
    }
}

public interface IAnalyticsApiClient
{
    Task<PerformanceMetricsDto?> GetPerformanceAsync(double riskFreeRate = 2.0);
    Task<CorrelationMatrixDto?> GetCorrelationAsync();
    Task<List<SectorAllocationDto>> GetSectorAllocationAsync();
    Task<List<RebalanceSuggestionDto>> GetRebalanceSuggestionsAsync(List<RebalanceTargetDto> targets);
}

public class AnalyticsApiClient : IAnalyticsApiClient
{
    private readonly HttpClient _http;
    public AnalyticsApiClient(HttpClient http) => _http = http;

    public Task<PerformanceMetricsDto?> GetPerformanceAsync(double riskFreeRate = 2.0) =>
        _http.GetFromJsonAsync<PerformanceMetricsDto>($"api/analytics/performance?riskFreeRate={riskFreeRate}");

    public Task<CorrelationMatrixDto?> GetCorrelationAsync() =>
        _http.GetFromJsonAsync<CorrelationMatrixDto>("api/analytics/correlation");

    public async Task<List<SectorAllocationDto>> GetSectorAllocationAsync() =>
        await _http.GetFromJsonAsync<List<SectorAllocationDto>>("api/analytics/sector-allocation") ?? new();

    public async Task<List<RebalanceSuggestionDto>> GetRebalanceSuggestionsAsync(List<RebalanceTargetDto> targets)
    {
        var response = await _http.PostAsJsonAsync("api/analytics/rebalance", targets);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<RebalanceSuggestionDto>>() ?? new();
    }
}
