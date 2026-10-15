using System.Collections.Concurrent;

namespace PortfolioApi.Services;

public interface ILivePriceService
{
    decimal? GetLatestPrice(string ticker);
    void SetPrice(string ticker, decimal price);
    IReadOnlyDictionary<string, decimal> GetAllPrices();
}

// Thread-safe in-memory cache shared across requests and background services.
public class LivePriceService : ILivePriceService
{
    private readonly ConcurrentDictionary<string, decimal> _prices = new();

    public decimal? GetLatestPrice(string ticker) =>
        _prices.TryGetValue(ticker, out var price) ? price : null;

    public void SetPrice(string ticker, decimal price) => _prices[ticker] = price;

    public IReadOnlyDictionary<string, decimal> GetAllPrices() =>
        new Dictionary<string, decimal>(_prices);
}
