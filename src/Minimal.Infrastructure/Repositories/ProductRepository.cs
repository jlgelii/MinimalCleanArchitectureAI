using Microsoft.EntityFrameworkCore;
using Minimal.Application.Common.Interfaces.Persistence;
using Minimal.Domain.Entities;
using Minimal.Application.Products.Queries.GetProducts;

namespace Minimal.Infrastructure.Repositories;

public sealed class ProductRepository(MinimalAIDbContext context) : IProductRepository
{
    public void Add(Product product) => context.Products.Add(product);

    public async Task<GetProductsResult.Success> GetProductsAsync(GetProductsQuery query, CancellationToken cancellationToken)
    {
        var products = context.Products.AsNoTracking();
        if (query.Search is not null)
        {
            var term = query.Search.ToUpperInvariant();
            products = products.Where(p => p.Name.ToUpper().Contains(term) || p.Description.ToUpper().Contains(term));
        }

        if (query.Category is not null)
        {
            var category = query.Category.ToUpperInvariant();
            products = products.Where(p => p.Category.ToUpper() == category);
        }

        var descending = query.SortDirection == "desc";
        var ordered = query.SortBy switch
        {
            "name" => descending ? products.OrderByDescending(p => p.Name) : products.OrderBy(p => p.Name),
            "description" => descending ? products.OrderByDescending(p => p.Description) : products.OrderBy(p => p.Description),
            "category" => descending ? products.OrderByDescending(p => p.Category) : products.OrderBy(p => p.Category),
            _ => descending ? products.OrderByDescending(p => p.Id) : products.OrderBy(p => p.Id)
        };

        IQueryable<Product> rows = ordered;
        if (query.SortBy != "id")
            rows = ordered.ThenBy(p => p.Id);

        int? total = null;
        if (query.Page is int page && query.PageSize is int size)
        {
            total = await products.CountAsync(cancellationToken);
            rows = rows.Skip((page - 1) * size).Take(size);
        }

        var items = await rows.Select(p => new GetProductsQueryResponse
        {
            Id = p.Id,
            Name = p.Name,
            Description = p.Description
        }).ToListAsync(cancellationToken);

        return new GetProductsResult.Success(items, total ?? items.Count, query.Page, query.PageSize);
    }

    public Task<Product?> GetByIdAsync(int id, CancellationToken cancellationToken)
        => context.Products.SingleOrDefaultAsync(p => p.Id == id, cancellationToken);
}
