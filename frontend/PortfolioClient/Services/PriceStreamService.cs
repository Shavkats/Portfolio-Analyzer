using Microsoft.AspNetCore.SignalR.Client;
using PortfolioAnalyzer.Shared;

namespace PortfolioClient.Services;

//Manages the SignalR connection for live price updates.
public class PriceStreamService : IAsyncDisposable
{
    private readonly HubConnection _connection;
    private bool _started;

    public event Action<LivePriceUpdate>? OnPriceUpdate;
    public event Action? OnConnectionChanged;
    public bool IsConnected => _connection.State == HubConnectionState.Connected;

    public PriceStreamService(string hubUrl)
    {
        _connection = new HubConnectionBuilder()
            .WithUrl(hubUrl)
            .WithAutomaticReconnect()
            .Build();

        _connection.On<LivePriceUpdate>("ReceivePriceUpdate", update => OnPriceUpdate?.Invoke(update));
        _connection.Reconnected += _ => { OnConnectionChanged?.Invoke(); return Task.CompletedTask; };
        _connection.Closed += _ => { OnConnectionChanged?.Invoke(); return Task.CompletedTask; };
    }

    public async Task StartAsync()
    {
        if (_started) return;
        _started = true;
        try
        {
            await _connection.StartAsync();
        }
        catch
        {
            _started = false; // Allow a retry if the API wasn't up yet
        }
        OnConnectionChanged?.Invoke();
    }

    public async ValueTask DisposeAsync() => await _connection.DisposeAsync();
}
