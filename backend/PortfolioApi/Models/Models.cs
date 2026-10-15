using PortfolioAnalyzer.Shared;

namespace PortfolioApi.Models;

public class Security
{
    public int Id { get; set; }
    public string Ticker { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public string Sector { get; set; } = string.Empty;
    public List<PriceBar> PriceBars { get; set; } = new();
    public List<Transaction> Transactions { get; set; } = new();
}

public class PriceBar
{
    public int Id { get; set; }
    public int SecurityId { get; set; }
    public Security? Security { get; set; }
    public DateOnly Date { get; set; }
    public decimal Open { get; set; }
    public decimal High { get; set; }
    public decimal Low { get; set; }
    public decimal Close { get; set; }
    public long Volume { get; set; }
}

// Transactions are the source of truth; positions, cost basis, and gains are calculated when queried.
public class Transaction
{
    public int Id { get; set; }
    public int SecurityId { get; set; }
    public Security? Security { get; set; }
    public DateOnly Date { get; set; }
    public TransactionType Type { get; set; }
    public int Quantity { get; set; }
    public decimal Price { get; set; }
}
