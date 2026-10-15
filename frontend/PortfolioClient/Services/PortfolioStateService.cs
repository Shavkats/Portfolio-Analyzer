using PortfolioAnalyzer.Shared;

namespace PortfolioClient.Services;

// Stores shared portfolio state and updates held positions when live prices change.
public class PortfolioStateService
{
    private readonly IPortfolioApiClient _portfolioApi;
    private readonly PriceStreamService _priceStream;

    public PortfolioSummaryDto? Summary { get; private set; }
    public bool IsLoading { get; private set; }
    public string? ErrorMessage { get; private set; }

    public event Action? StateChanged;

    public PortfolioStateService(IPortfolioApiClient portfolioApi, PriceStreamService priceStream)
    {
        _portfolioApi = portfolioApi;
        _priceStream = priceStream;
        _priceStream.OnPriceUpdate += HandleLivePriceUpdate;
    }

    public async Task LoadAsync()
    {
        IsLoading = true;
        ErrorMessage = null;
        NotifyStateChanged();
        try
        {
            Summary = await _portfolioApi.GetSummaryAsync();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not load portfolio: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
            NotifyStateChanged();
        }
    }

    public Task RefreshAsync() => LoadAsync();

    private void HandleLivePriceUpdate(LivePriceUpdate update)
    {
        if (Summary is null) return;

        var existing = Summary.Positions.FirstOrDefault(p => p.Ticker == update.Ticker);
        if (existing is null) return; // Not held; nothing to update

        var marketValue = existing.Quantity * update.Price;
        var updatedPosition = existing with
        {
            LatestPrice = update.Price,
            MarketValue = marketValue,
            UnrealizedGainLoss = marketValue - existing.CostBasis,
        };

        var positions = Summary.Positions.Select(p => p.Ticker == update.Ticker ? updatedPosition : p).ToList();

        Summary = Summary with
        {
            Positions = positions,
            TotalMarketValue = positions.Sum(p => p.MarketValue),
            TotalUnrealizedGainLoss = positions.Sum(p => p.UnrealizedGainLoss),
        };

        NotifyStateChanged();
    }

    private void NotifyStateChanged() => StateChanged?.Invoke();
}
