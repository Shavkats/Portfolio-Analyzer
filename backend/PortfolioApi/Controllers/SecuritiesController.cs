using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PortfolioApi.Data;
using PortfolioAnalyzer.Shared;

namespace PortfolioApi.Controllers;

[ApiController]
[Route("api/securities")]
public class SecuritiesController : ControllerBase
{
    private readonly AppDbContext _db;
    public SecuritiesController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<SecurityDto>>> GetSecurities()
    {
        var securities = await _db.Securities.OrderBy(s => s.Ticker).ToListAsync();
        return Ok(securities.Select(s => new SecurityDto(s.Id, s.Ticker, s.CompanyName, s.Sector)).ToList());
    }

    [HttpGet("{ticker}/prices")]
    public async Task<ActionResult<List<PriceBarDto>>> GetPriceHistory(string ticker, [FromQuery] int days = 180)
    {
        var security = await _db.Securities.FirstOrDefaultAsync(s => s.Ticker == ticker);
        if (security is null) return NotFound(new { error = $"Security '{ticker}' not found." });

        var bars = await _db.PriceBars
            .Where(p => p.SecurityId == security.Id)
            .OrderByDescending(p => p.Date)
            .Take(days)
            .OrderBy(p => p.Date)
            .ToListAsync();

        return Ok(bars.Select(b => new PriceBarDto(b.Date, b.Open, b.High, b.Low, b.Close, b.Volume)).ToList());
    }
}
