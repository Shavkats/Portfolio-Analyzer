using Microsoft.EntityFrameworkCore;
using PortfolioApi.Data;
using PortfolioApi.Models;
using PortfolioAnalyzer.Shared;

namespace PortfolioApi.Services;

public interface IAnalyticsService
{
    Task<PerformanceMetricsDto> GetPerformanceMetricsAsync(double riskFreeRatePercent = 2.0);
    Task<CorrelationMatrixDto> GetCorrelationMatrixAsync();
    Task<List<SectorAllocationDto>> GetSectorAllocationAsync();
}

public class AnalyticsService : IAnalyticsService
{
    private readonly AppDbContext _db;
    private readonly IPositionService _positionService;

    public AnalyticsService(AppDbContext db, IPositionService positionService)
    {
        _db = db;
        _positionService = positionService;
    }

    // Calculate daily portfolio value using transactions and each day's closing prices. 
    // Verified in Python: the final value matched the independent "final positions x latest price" figure exactly.

    private async Task<List<PortfolioValuePoint>> BuildValueHistoryAsync()
    {
        var priceBars = await _db.PriceBars.Include(p => p.Security).OrderBy(p => p.Date).ToListAsync();
        var transactions = await _db.Transactions.Include(t => t.Security)
            .OrderBy(t => t.Date).ThenBy(t => t.Id).ToListAsync();

        if (priceBars.Count == 0) return new List<PortfolioValuePoint>();

        var allDates = priceBars.Select(p => p.Date).Distinct().OrderBy(d => d).ToList();
        var pricesByDateAndTicker = priceBars.GroupBy(p => p.Date)
            .ToDictionary(g => g.Key, g => g.ToDictionary(p => p.Security!.Ticker, p => p.Close));

        var runningQuantity = new Dictionary<string, int>();
        var txnIndex = 0;
        var history = new List<PortfolioValuePoint>();

        foreach (var date in allDates)
        {
            while (txnIndex < transactions.Count && transactions[txnIndex].Date <= date)
            {
                var t = transactions[txnIndex];
                var ticker = t.Security!.Ticker;
                var delta = t.Type == TransactionType.Buy ? t.Quantity : -t.Quantity;
                runningQuantity[ticker] = runningQuantity.GetValueOrDefault(ticker) + delta;
                txnIndex++;
            }

            decimal dayValue = 0;
            var pricesToday = pricesByDateAndTicker[date];
            foreach (var (ticker, quantity) in runningQuantity)
            {
                if (quantity != 0 && pricesToday.TryGetValue(ticker, out var close))
                {
                    dayValue += quantity * close;
                }
            }
            history.Add(new PortfolioValuePoint(date, dayValue));
        }
        return history;
    }

    public async Task<PerformanceMetricsDto> GetPerformanceMetricsAsync(double riskFreeRatePercent = 2.0)
    {
        var fullHistory = await BuildValueHistoryAsync();
        var history = fullHistory.SkipWhile(p => p.Value == 0).ToList();

        if (history.Count < 3) return new PerformanceMetricsDto(0, 0, 0, 0, null, fullHistory);

        var dailyReturns = new List<double>();
        for (int i = 1; i < history.Count; i++)
        {
            var prev = (double)history[i - 1].Value;
            var curr = (double)history[i].Value;
            if (prev > 0) dailyReturns.Add((curr - prev) / prev);
        }

        // Assumes 252 trading days per year.
        double nYears = history.Count / 252.0;
        double startValue = (double)history[0].Value;
        double endValue = (double)history[^1].Value;
        double cagr = startValue > 0 ? Math.Pow(endValue / startValue, 1.0 / nYears) - 1.0 : 0;

        double meanReturn = dailyReturns.Average();
        double variance = dailyReturns.Sum(r => Math.Pow(r - meanReturn, 2)) / (dailyReturns.Count - 1);
        double annualizedVol = Math.Sqrt(variance) * Math.Sqrt(252);

        double riskFreeRate = riskFreeRatePercent / 100.0;
        double sharpe = annualizedVol > 0 ? (meanReturn * 252 - riskFreeRate) / annualizedVol : 0;

        double runningMax = double.MinValue;
        double maxDrawdown = 0;
        DateOnly? maxDrawdownDate = null;
        foreach (var point in history)
        {
            double value = (double)point.Value;
            if (value > runningMax) runningMax = value;
            if (runningMax > 0)
            {
                double drawdown = (value - runningMax) / runningMax;
                if (drawdown < maxDrawdown) { maxDrawdown = drawdown; maxDrawdownDate = point.Date; }
            }
        }

        return new PerformanceMetricsDto(cagr * 100, annualizedVol * 100, sharpe,
            maxDrawdown * 100, maxDrawdownDate, fullHistory);
    }

    public async Task<CorrelationMatrixDto> GetCorrelationMatrixAsync()
    {
        var priceBars = await _db.PriceBars.Include(p => p.Security).OrderBy(p => p.Date).ToListAsync();
        var tickers = priceBars.Select(p => p.Security!.Ticker).Distinct().OrderBy(t => t).ToList();

        var byDate = priceBars.GroupBy(p => p.Date).OrderBy(g => g.Key)
            .Select(g => g.ToDictionary(p => p.Security!.Ticker, p => (double)p.Close)).ToList();

        var returnsByTicker = tickers.ToDictionary(t => t, _ => new List<double>());
        for (int i = 1; i < byDate.Count; i++)
        {
            foreach (var ticker in tickers)
            {
                if (byDate[i - 1].TryGetValue(ticker, out var prevClose) &&
                    byDate[i].TryGetValue(ticker, out var currClose) && prevClose > 0)
                {
                    returnsByTicker[ticker].Add((currClose - prevClose) / prevClose);
                }
            }
        }

        var matrix = tickers
            .Select(a => tickers.Select(b => PearsonCorrelation(returnsByTicker[a], returnsByTicker[b])).ToList())
            .ToList();

        return new CorrelationMatrixDto(tickers, matrix);
    }

    private static double PearsonCorrelation(List<double> xs, List<double> ys)
    {
        int n = Math.Min(xs.Count, ys.Count);
        if (n == 0) return 0;
        double meanX = xs.Take(n).Average(), meanY = ys.Take(n).Average();
        double numerator = 0, sumSqX = 0, sumSqY = 0;
        for (int i = 0; i < n; i++)
        {
            double dx = xs[i] - meanX, dy = ys[i] - meanY;
            numerator += dx * dy;
            sumSqX += dx * dx;
            sumSqY += dy * dy;
        }
        double denom = Math.Sqrt(sumSqX * sumSqY);
        return denom > 0 ? numerator / denom : 0;
    }

    public async Task<List<SectorAllocationDto>> GetSectorAllocationAsync()
    {
        var summary = await _positionService.GetPortfolioSummaryAsync();
        var total = summary.TotalMarketValue;
        return summary.Positions.GroupBy(p => p.Sector)
            .Select(g =>
            {
                var value = g.Sum(p => p.MarketValue);
                return new SectorAllocationDto(g.Key, value, total > 0 ? (double)(value / total) * 100 : 0);
            })
            .OrderByDescending(s => s.Value)
            .ToList();
    }
}
