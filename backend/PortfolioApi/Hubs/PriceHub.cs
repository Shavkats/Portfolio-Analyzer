using Microsoft.AspNetCore.SignalR;

namespace PortfolioApi.Hubs;

public class PriceHub : Hub
{
    // Intentionally empty: PriceSimulatorService broadcasts to all clients via
    // IHubContext<PriceHub> from outside any client's Hub method call.
}
