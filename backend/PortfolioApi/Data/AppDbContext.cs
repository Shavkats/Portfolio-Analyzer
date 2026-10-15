using Microsoft.EntityFrameworkCore;
using PortfolioApi.Models;

namespace PortfolioApi.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Security> Securities => Set<Security>();
    public DbSet<PriceBar> PriceBars => Set<PriceBar>();
    public DbSet<Transaction> Transactions => Set<Transaction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Security>().HasIndex(s => s.Ticker).IsUnique();

        // Use consistent decimal precision for financial values. 
        modelBuilder.Entity<PriceBar>().Property(p => p.Open).HasPrecision(18, 4);
        modelBuilder.Entity<PriceBar>().Property(p => p.High).HasPrecision(18, 4);
        modelBuilder.Entity<PriceBar>().Property(p => p.Low).HasPrecision(18, 4);
        modelBuilder.Entity<PriceBar>().Property(p => p.Close).HasPrecision(18, 4);
        modelBuilder.Entity<Transaction>().Property(t => t.Price).HasPrecision(18, 4);
        modelBuilder.Entity<PriceBar>().HasIndex(p => new { p.SecurityId, p.Date }).IsUnique();
        modelBuilder.Entity<PriceBar>().HasOne(p => p.Security).WithMany(s => s.PriceBars)
            .HasForeignKey(p => p.SecurityId).OnDelete(DeleteBehavior.Cascade);

        // Prevent deleting securities that have transaction history.
        modelBuilder.Entity<Transaction>().HasOne(t => t.Security).WithMany(s => s.Transactions)
            .HasForeignKey(t => t.SecurityId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Transaction>().HasIndex(t => t.Date);
    }
}
