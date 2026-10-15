# 📈 Stock Portfolio Analyzer

A portfolio analysis application built with **Blazor WebAssembly, MudBlazor, ASP.NET Core 10, EF Core, SQLite, and SignalR**.

The frontend uses typed `HttpClient` services for API requests and SignalR for live price updates. Portfolio calculations and data access are handled by the backend, while the frontend manages application state and visualizations.

## ✨ Features

- **Portfolio dashboard:** Market value, cost basis, realized and unrealized gains/losses, portfolio value history, and sector allocation.
- **Holdings:** Positions, average cost, latest price, and gains/losses.
- **Transactions:** Record and review buy and sell transactions.
- **Analytics:** CAGR, annualized volatility, Sharpe ratio, maximum drawdown, and correlation matrix.
- **Rebalancing:** Calculate suggested buys and sells for target portfolio weights.
- **Security details:** Historical candlestick charts with 10-day and 30-day moving averages.
- **Live prices:** Simulated price updates delivered through SignalR.

## 🛠️ Requirements

- .NET 10 SDK
- Python 3, if regenerating the sample data
- Visual Studio or another editor that supports .NET development

## 🚀 Running the application

### 1\. Start both projects

Open `PortfolioAnalyzer.sln` in Visual Studio and configure `PortfolioApi` and `PortfolioClient` as multiple startup projects. Start the API first, using the HTTPS launch profile for both projects.

Alternatively, run each project in a separate terminal:

```
cd backend/PortfolioApi
dotnet run
```

```
cd frontend/PortfolioClient
dotnet run
```

The default launch URLs are:

| Project | URL |
| --- | --- |
| PortfolioApi | `https://localhost:7050` |
| PortfolioClient | `https://localhost:7100` |

### 2\. Configure the API URL

The frontend reads `ApiBaseUrl` from `frontend/PortfolioClient/wwwroot/appsettings.json`.

```
{
  "ApiBaseUrl": "https://localhost:7050/"
}
```

If the API runs on another port, update this setting accordingly.

### 3\. Database initialization

On startup, the API creates the SQLite database and seeds it from the CSV files in `backend/PortfolioApi/data` if no securities exist.

To regenerate the sample data:

```
python tools/generate_data.py backend/PortfolioApi/data
```

The generator uses fixed seeds to make the generated dataset reproducible.

## 🏗️ Architecture

```
PortfolioAnalyzer
├── Shared/PortfolioAnalyzer.Shared
│   └── DTOs and enums shared by the client and API
├── backend/PortfolioApi
│   ├── Controllers       REST endpoints
│   ├── Models            Database entities
│   ├── Data              EF Core context and CSV seeder
│   ├── Services          Portfolio calculations and business logic
│   ├── Hubs              SignalR price hub
│   └── BackgroundServices
│       └── PriceSimulatorService
└── frontend/PortfolioClient
    ├── Services          API clients, live price stream, shared state
    ├── Components        Candlestick chart and correlation heatmap
    └── Pages             Dashboard, Holdings, Transactions,
                          Analytics, Rebalancing, Security Detail
```

### Data flow

- **REST / HttpClient:** Portfolio summaries, securities, transactions, price history, and analytics.
- **SignalR:** Server-to-client live price updates.
- **SQLite:** Persistent securities, historical prices, and transactions.
- **Shared project:** Common DTOs and enums to keep API contracts consistent.

## 🧠 Design decisions

- **Separation of concerns:** Controllers handle HTTP requests; services implement business logic; EF Core handles database access.
- **Typed HTTP clients:** `IHttpClientFactory` provides a separate client for each API area.
- **SignalR for live updates:** The server pushes price changes rather than requiring repeated polling requests.
- **Shared client state:** `PortfolioStateService` stores the portfolio summary and notifies components when it changes. Live price updates recalculate affected market values and unrealized gains without reloading the entire portfolio.
- **Transactions as the source of truth:** Positions and gains are derived from transaction history rather than stored separately.
- **Weighted-average cost:** Buys update the average cost basis; sells realize gains or losses at that average cost.
- **Historical sell validation:** A sell is checked against the holdings available on the transaction date, supporting backdated transactions.
- **Charts:** MudBlazor renders standard charts, while custom C#/SVG components render candlesticks and the correlation heatmap without JavaScript interop.
- **Dependency injection:** The background price simulator uses `IServiceScopeFactory` to access the scoped `AppDbContext` safely.

## 🧮 Calculation verification

The portfolio and analytics algorithms were checked independently in Python against the supplied dataset. The following results were reported:

| Check | Result |
| --- | --- |
| Final portfolio value | $99,258.61 |
| Total suggested buys and sells for an equal-weight rebalance | $37,285.29 each |
| CAGR | 73.71% |
| Annualized volatility | 31.62% |
| Sharpe ratio (2% risk-free rate) | 1.84 |
| Maximum drawdown | -22.44% |

These are reference results for the supplied synthetic dataset, not expected investment returns.

**Verification limitation:** The original development environment did not have the .NET SDK available, so the C# and Razor code had not been compiled or run at that point. The Python checks validate the relevant calculations independently; they do not prove that the application builds or that the C# implementation behaves identically.

## 🔧 Troubleshooting

### `TypeError: Failed to fetch`

Open the browser's developer tools (F12) and inspect the Console and Network tabs.

| Error | Possible cause | Suggested fix |
| --- | --- | --- |
| `ERR_CONNECTION_REFUSED` | API is not running or the URL is incorrect | Check `ApiBaseUrl` and the API launch URL. |
| `ERR_CERT_AUTHORITY_INVALID` | HTTPS development certificate is not trusted | Run `dotnet dev-certs https --trust` and restart the browser. |
| CORS error | The API rejected the frontend origin | Check the CORS policy in `PortfolioApi/Program.cs`. |

You can also open `https://localhost:7050/api/securities` directly to check whether the API responds. Adjust the URL if the API uses a different port.

The API currently permits loopback origins for local development. Restrict the CORS policy to the intended frontend origins before deployment.

### SQLite dependency warning (NU1903)

The API uses EF Core SQLite `10.0.12` to address the SQLite native dependency warning described in the project's dependency investigation.

After restoring packages, inspect the resolved dependencies:

```
dotnet list backend/PortfolioApi package --include-transitive
```

Check the resolved `SQLitePCLRaw` package versions against the relevant security advisory and NuGet audit results. If you change EF Core versions, verify the transitive dependency versions again.

### Swagger / OpenAPI

Swagger is not configured in this project. Add an OpenAPI implementation if interactive API documentation is required.

## ⚠️ Known limitations

- A single portfolio is supported; there are no users or authentication.
- Live prices are simulated and are not persisted.
- Historical portfolio performance uses historical closing prices, so it can differ from the current live portfolio value.
- The sample dataset is synthetic and is not representative of actual market performance.
- Moving-average windows are fixed at 10 and 30 days.
- The risk-free rate defaults to 2%.
- Some configuration, including the fallback API URL, is defined in code.
- Automated tests have not been included.

This project is intended as a portfolio-analysis and software-development demonstration, not as a production trading platform or investment recommendation.

## A few final recommendations

### 1\. Keep the icons

I would use icons for the main headings only, as above. They make the README easier to scan without making it look overly decorative. GitHub supports these standard emoji in Markdown.

### 2\. Consider removing the detailed package-version history

I shortened the SQLite section because the original explanation of the CVE, publication date, patched-version range, and EF Core issue is quite specific. The README is easier to maintain if it describes what dependency to check rather than permanently documenting the history of a particular warning.

If the dependency warning remains an active issue in your project, keep the relevant package versions and advisory details in a dedicated dependency note.

### 3\. Update the verification section after the first successful build

Once you have built and run both projects, replace the verification limitation with the actual results. Ideally, confirm:

- Both projects compile successfully.
- The database initializes and seeds correctly.
- The frontend can reach the API.
- SignalR connects and live prices update the holdings.
- Transaction validation and analytics work with the supplied dataset.

My overall recommendation: This shorter README retains the information a developer needs to understand, run, troubleshoot, and evaluate the project without making them read every implementation detail before getting started.