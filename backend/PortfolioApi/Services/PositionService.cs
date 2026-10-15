using Microsoft.EntityFrameworkCore;
using PortfolioApi.Data;
using PortfolioApi.Models;
using PortfolioAnalyzer.Shared;

namespace PortfolioApi.Services;

public interface IPositionService
{
    Task<PortfolioSummaryDto> GetPortfolioSummaryAsync();
}

public class PositionService : IPositionService
{
    private readonly AppDbContext _db;
    private readonly ILivePriceService _livePriceService;

    public PositionService(AppDbContext db, ILivePriceService livePriceService)
    {
        _db = db;
        _livePriceService = livePriceService;
    }

    // Also used by TransactionsController class to validate
    // sells against holdings as of a specific date.
    public class RunningPosition
    {
        public int Quantity;
        public decimal AverageCost;
        public decimal RealizedGainLoss;
    }

    // Calculates holdings and realized gains using weighted-average cost. 
    // Verified in Python first (including an oversell guard).
    public static RunningPosition ComputePosition(IEnumerable<Transaction> transactionsForOneSecurity)
    {
        var position = new RunningPosition();
        foreach (var t in transactionsForOneSecurity.OrderBy(t => t.Date).ThenBy(t => t.Id))
        {
            if (t.Type == TransactionType.Buy)
            {
                var newQuantity = position.Quantity + t.Quantity;
                position.AverageCost = newQuantity > 0
                    ? (position.Quantity * position.AverageCost + t.Quantity * t.Price) / newQuantity
                    : 0m;
                position.Quantity = newQuantity;
            }
            else
            {
                if (t.Quantity > position.Quantity)
                {
                    throw new InvalidOperationException(
                        $"Transaction history inconsistency: attempted to sell {t.Quantity} shares " +
                        $"on {t.Date} but only {position.Quantity} were held at that point.");
                }
                position.RealizedGainLoss += (t.Price - position.AverageCost) * t.Quantity;
                position.Quantity -= t.Quantity;
            }
        }
        return position;
    }

    public async Task<PortfolioSummaryDto> GetPortfolioSummaryAsync()
    {
        var securities = await _db.Securities.Include(s => s.Transactions).ToListAsync();

        var positions = new List<PositionDto>();
        decimal totalMarketValue = 0, totalCostBasis = 0, totalUnrealized = 0, totalRealized = 0;

        foreach (var security in securities)
        {
            var running = ComputePosition(security.Transactions);
            if (running.Quantity == 0 && running.RealizedGainLoss == 0) continue;

            var latestPrice = await GetLatestPriceAsync(security);
            var marketValue = running.Quantity * latestPrice;
            var costBasis = running.Quantity * running.AverageCost;
            var unrealized = marketValue - costBasis;

            positions.Add(new PositionDto(
                security.Ticker, security.CompanyName, security.Sector,
                running.Quantity, running.AverageCost, latestPrice,
                marketValue, costBasis, unrealized, running.RealizedGainLoss));

            totalMarketValue += marketValue;
            totalCostBasis += costBasis;
            totalUnrealized += unrealized;
            totalRealized += running.RealizedGainLoss;
        }

        return new PortfolioSummaryDto(totalMarketValue, totalCostBasis, totalUnrealized, totalRealized,
            positions.OrderByDescending(p => p.MarketValue).ToList());
    }

    private async Task<decimal> GetLatestPriceAsync(Security security)
    {
        // Prefer the live price (SignalR-simulated); fall back to the latest historical close
        var livePrice = _livePriceService.GetLatestPrice(security.Ticker);
        if (livePrice.HasValue) return livePrice.Value;

        var lastBar = await _db.PriceBars
            .Where(p => p.SecurityId == security.Id)
            .OrderByDescending(p => p.Date)
            .FirstOrDefaultAsync();
        return lastBar?.Close ?? 0m;
    }
}
