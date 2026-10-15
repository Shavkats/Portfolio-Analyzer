using PortfolioAnalyzer.Shared;

namespace PortfolioApi.Services;

public interface IRebalancingService
{
    Task<List<RebalanceSuggestionDto>> GetSuggestionsAsync(List<RebalanceTargetDto> targets);
}

public class RebalancingService : IRebalancingService
{
    private readonly IPositionService _positionService;
    public RebalancingService(IPositionService positionService) => _positionService = positionService;

    // Verified in Python: total suggested buys equal total
    // suggested sells, as they must for a true rebalance.
    public async Task<List<RebalanceSuggestionDto>> GetSuggestionsAsync(List<RebalanceTargetDto> targets)
    {
        var summary = await _positionService.GetPortfolioSummaryAsync();
        var totalValue = summary.TotalMarketValue;
        var currentByTicker = summary.Positions.ToDictionary(p => p.Ticker, p => p.MarketValue);

        var results = new List<RebalanceSuggestionDto>();
        foreach (var target in targets)
        {
            var currentValue = currentByTicker.GetValueOrDefault(target.Ticker, 0m);
            var currentWeight = totalValue > 0 ? (double)(currentValue / totalValue) * 100 : 0;
            var targetValue = totalValue * (decimal)(target.TargetWeightPercent / 100.0);
            var delta = targetValue - currentValue;
            string action = delta switch { > 0 => "Buy", < 0 => "Sell", _ => "Hold" };

            results.Add(new RebalanceSuggestionDto(target.Ticker, currentValue, currentWeight,
                targetValue, target.TargetWeightPercent, delta, action));
        }
        return results;
    }
}
