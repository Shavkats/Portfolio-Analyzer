using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PortfolioAnalyzer.Shared;
using PortfolioApi.Data;
using PortfolioApi.Models;
using PortfolioApi.Services;

namespace PortfolioApi.Controllers;

[ApiController]
[Route("api/transactions")]
public class TransactionsController : ControllerBase
{
    private readonly AppDbContext _db;
    public TransactionsController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<TransactionDto>>> GetTransactions()
    {
        var transactions = await _db.Transactions.Include(t => t.Security)
            .OrderByDescending(t => t.Date).ThenByDescending(t => t.Id).ToListAsync();
        return Ok(transactions.Select(t =>
            new TransactionDto(t.Id, t.Security!.Ticker, t.Date, t.Type, t.Quantity, t.Price)).ToList());
    }

    [HttpPost]
    public async Task<ActionResult<TransactionDto>> CreateTransaction(CreateTransactionDto dto)
    {
        if (dto.Quantity <= 0) return BadRequest(new { error = "Quantity must be positive." });
        if (dto.Price <= 0) return BadRequest(new { error = "Price must be positive." });

        var security = await _db.Securities.Include(s => s.Transactions)
            .FirstOrDefaultAsync(s => s.Ticker == dto.Ticker);
        if (security is null) return NotFound(new { error = $"Security '{dto.Ticker}' not found." });

        if (dto.Type == TransactionType.Sell)
        {
            // Check holdings on the transaction date to support backdated transactions. 
            var prior = security.Transactions.Where(t => t.Date <= dto.Date);
            var positionAtDate = PositionService.ComputePosition(prior);
            if (dto.Quantity > positionAtDate.Quantity)
            {
                return BadRequest(new
                {
                    error = $"Cannot sell {dto.Quantity} shares of {dto.Ticker} on {dto.Date} -- " +
                            $"only {positionAtDate.Quantity} would be held at that point."
                });
            }
        }

        var transaction = new Transaction
        {
            SecurityId = security.Id,
            Date = dto.Date,
            Type = dto.Type,
            Quantity = dto.Quantity,
            Price = dto.Price,
        };
        _db.Transactions.Add(transaction);
        await _db.SaveChangesAsync();

        return Ok(new TransactionDto(transaction.Id, security.Ticker, transaction.Date,
            transaction.Type, transaction.Quantity, transaction.Price));
    }
}
