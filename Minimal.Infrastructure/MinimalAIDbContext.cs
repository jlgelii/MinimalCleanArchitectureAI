using Microsoft.EntityFrameworkCore;
using Minimal.Application.Persistence;
using Minimal.Domain.Entities;

namespace Minimal.Infrastructure;

public sealed class MinimalAIDbContext(DbContextOptions<MinimalAIDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var product = modelBuilder.Entity<Product>();
        product.ToTable("Product");
        product.Property(p => p.IsDeleted).IsConcurrencyToken();
        product.HasQueryFilter(p => !p.IsDeleted);
        product.HasData(
            new Product { Id = 1, Name = "Valentino Uomo", Description = "Perfumes", Category = "Perfume" },
            new Product { Id = 2, Name = "Dior Sauvage", Description = "Perfumes", Category = "Perfume" },
            new Product { Id = 3, Name = "Clover", Description = "Chips", Category = "Chips" },
            new Product { Id = 4, Name = "Safeguard", Description = "Bar soap", Category = "Soap" });
    }
}
