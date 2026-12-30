using Microsoft.EntityFrameworkCore;
using Minimal.Application.Common.Interfaces.Persistence;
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
            new { Id = 1, Name = "Valentino Uomo", Description = "Perfumes", Category = "Perfume", CreatedBy = 0, IsDeleted = false },
            new { Id = 2, Name = "Dior Sauvage", Description = "Perfumes", Category = "Perfume", CreatedBy = 0, IsDeleted = false },
            new { Id = 3, Name = "Clover", Description = "Chips", Category = "Chips", CreatedBy = 0, IsDeleted = false },
            new { Id = 4, Name = "Safeguard", Description = "Bar soap", Category = "Soap", CreatedBy = 0, IsDeleted = false });
    }
}
