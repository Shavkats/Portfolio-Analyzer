using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MudBlazor.Services;
using PortfolioClient;
using PortfolioClient.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Ensure the API base URL has a trailing slash for relative URLs.
var apiBaseUrl = (builder.Configuration["ApiBaseUrl"] ?? "https://localhost:7050/").TrimEnd('/') + "/";
Console.WriteLine($"[PortfolioClient] API base URL: {apiBaseUrl}"); // shows in the browser DevTools console

builder.Services.AddMudServices();

// Typed clients via IHttpClientFactory: each interface gets its own configured HttpClient
builder.Services.AddHttpClient<IPortfolioApiClient, PortfolioApiClient>(c => c.BaseAddress = new Uri(apiBaseUrl));
builder.Services.AddHttpClient<ISecurityApiClient, SecurityApiClient>(c => c.BaseAddress = new Uri(apiBaseUrl));
builder.Services.AddHttpClient<ITransactionApiClient, TransactionApiClient>(c => c.BaseAddress = new Uri(apiBaseUrl));
builder.Services.AddHttpClient<IAnalyticsApiClient, AnalyticsApiClient>(c => c.BaseAddress = new Uri(apiBaseUrl));

// SignalR is reserved for the live price feed.
// HTTP clients handle regular API requests.
builder.Services.AddScoped(_ => new PriceStreamService($"{apiBaseUrl}hubs/prices"));
builder.Services.AddScoped<PortfolioStateService>();

await builder.Build().RunAsync();
