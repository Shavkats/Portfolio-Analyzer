using System.Text.Json.Serialization;

namespace PortfolioAnalyzer.Shared;

// Sent over the wire as "Buy" / "Sell" rather than 0 / 1. The converter is declared here, on the
// shared contract, so the API and the Blazor client always agree -- previously only the API had a
// string-enum converter configured, so the client could not read the API's responses.
// (The generic converter is trimming/AOT-friendly, which matters for Blazor WebAssembly.)
[JsonConverter(typeof(JsonStringEnumConverter<TransactionType>))]
public enum TransactionType { Buy, Sell }

public record SecurityDto(int Id, string Ticker, string CompanyName, string Sector);

public record PriceBarDto(DateOnly Date, decimal Open, decimal High, decimal Low, decimal Close, long Volume);

public record TransactionDto(int Id, string Ticker, DateOnly Date, TransactionType Type, int Quantity, decimal Price);

public record CreateTransactionDto(string Ticker, DateOnly Date, TransactionType Type, int Quantity, decimal Price);

public record PositionDto(
    string Ticker, string CompanyName, string Sector, int Quantity, decimal AverageCost,
    decimal LatestPrice, decimal MarketValue, decimal CostBasis,
    decimal UnrealizedGainLoss, decimal RealizedGainLoss);

public record PortfolioSummaryDto(
    decimal TotalMarketValue, decimal TotalCostBasis,
    decimal TotalUnrealizedGainLoss, decimal TotalRealizedGainLoss, List<PositionDto> Positions);

public record PortfolioValuePoint(DateOnly Date, decimal Value);

public record PerformanceMetricsDto(
    double CagrPercent, double AnnualizedVolatilityPercent, double SharpeRatio,
    double MaxDrawdownPercent, DateOnly? MaxDrawdownDate, List<PortfolioValuePoint> ValueHistory);

public record CorrelationMatrixDto(List<string> Tickers, List<List<double>> Matrix);

public record SectorAllocationDto(string Sector, decimal Value, double WeightPercent);

public record RebalanceTargetDto(string Ticker, double TargetWeightPercent);

public record RebalanceSuggestionDto(
    string Ticker, decimal CurrentValue, double CurrentWeightPercent,
    decimal TargetValue, double TargetWeightPercent, decimal DeltaValue, string Action);

public record LivePriceUpdate(string Ticker, decimal Price, decimal ChangePercent, DateTime TimestampUtc);
