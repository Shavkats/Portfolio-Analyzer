using System.Globalization;
using PortfolioApi.Models;
using PortfolioAnalyzer.Shared;

namespace PortfolioApi.Data;

public static class DbInitializer
{
    public static void Seed(AppDbContext db, string contentRootPath)
    {
        db.Database.EnsureCreated();

        // Seed only an empty database.
        if (db.Securities.Any()) return;

        var dataDir = Path.Combine(contentRootPath, "data");

        var securityByTicker = new Dictionary<string, Security>();
        foreach (var line in File.ReadLines(Path.Combine(dataDir, "securities.csv")).Skip(1))
        {
            var cols = line.Split(',');
            var security = new Security { Ticker = cols[0], CompanyName = cols[1], Sector = cols[2] };
            securityByTicker[cols[0]] = security;
            db.Securities.Add(security);
        }

        // Save first so each security has an ID for related records.
        db.SaveChanges();

        var priceBars = new List<PriceBar>();
        foreach (var line in File.ReadLines(Path.Combine(dataDir, "prices.csv")).Skip(1))
        {
            var cols = line.Split(',');
            priceBars.Add(new PriceBar
            {
                SecurityId = securityByTicker[cols[0]].Id,
                Date = DateOnly.Parse(cols[1], CultureInfo.InvariantCulture),
                Open = decimal.Parse(cols[2], CultureInfo.InvariantCulture),
                High = decimal.Parse(cols[3], CultureInfo.InvariantCulture),
                Low = decimal.Parse(cols[4], CultureInfo.InvariantCulture),
                Close = decimal.Parse(cols[5], CultureInfo.InvariantCulture),
                Volume = long.Parse(cols[6], CultureInfo.InvariantCulture),
            });
        }
        db.PriceBars.AddRange(priceBars);

        foreach (var line in File.ReadLines(Path.Combine(dataDir, "transactions.csv")).Skip(1))
        {
            var cols = line.Split(',');
            db.Transactions.Add(new Transaction
            {
                SecurityId = securityByTicker[cols[1]].Id,
                Date = DateOnly.Parse(cols[2], CultureInfo.InvariantCulture),
                Type = cols[3] == "Buy" ? TransactionType.Buy : TransactionType.Sell,
                Quantity = int.Parse(cols[4], CultureInfo.InvariantCulture),
                Price = decimal.Parse(cols[5], CultureInfo.InvariantCulture),
            });
        }
        db.SaveChanges();
    }
}
