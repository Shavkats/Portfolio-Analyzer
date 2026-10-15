using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using PortfolioApi.Data;
using PortfolioApi.Hubs;
using PortfolioApi.Services;
using PortfolioAnalyzer.Shared;

namespace PortfolioApi.BackgroundServices;

public class PriceSimulatorService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IHubContext<PriceHub> _hubContext;
    private readonly ILivePriceService _livePriceService;
    private readonly Random _random = new();

    private static readonly TimeSpan TickInterval = TimeSpan.FromSeconds(3);
    private const double MaxTickChangeFraction = 0.004; // Maximum price change per tick: 0.4%

    public PriceSimulatorService(
        IServiceScopeFactory scopeFactory, IHubContext<PriceHub> hubContext, ILivePriceService livePriceService)
    {
        _scopeFactory = scopeFactory;
        _hubContext = hubContext;
        _livePriceService = livePriceService;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await InitializeFromLatestHistoricalClosesAsync(stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(TickInterval, stoppingToken);
                await TickAllPricesAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break; // normal shutdown
            }
        }
    }

    private async Task InitializeFromLatestHistoricalClosesAsync(CancellationToken ct)
    {
        // Create a scope because BackgroundService is a singleton and AppDbContext is scoped.
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var securities = await db.Securities.Include(s => s.PriceBars).ToListAsync(ct);
        foreach (var security in securities)
        {
            var lastBar = security.PriceBars.OrderByDescending(p => p.Date).FirstOrDefault();
            if (lastBar is not null) _livePriceService.SetPrice(security.Ticker, lastBar.Close);
        }
    }

    private async Task TickAllPricesAsync(CancellationToken ct)
    {
        foreach (var (ticker, currentPrice) in _livePriceService.GetAllPrices())
        {
            var changeFraction = (_random.NextDouble() - 0.5) * 2 * MaxTickChangeFraction;
            var newPrice = Math.Max(0.01m, currentPrice * (1 + (decimal)changeFraction));
            _livePriceService.SetPrice(ticker, newPrice);

            var update = new LivePriceUpdate(
                ticker, Math.Round(newPrice, 2), Math.Round((decimal)changeFraction * 100, 3), DateTime.UtcNow);
            await _hubContext.Clients.All.SendAsync("ReceivePriceUpdate", update, ct);
        }
    }
}
