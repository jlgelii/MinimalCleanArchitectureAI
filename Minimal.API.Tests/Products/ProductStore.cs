using Minimal.Application.Persistence;
using Minimal.Application.Products.Queries.GetProducts;
using Minimal.Application.Repositories;
using Minimal.Domain.Entities;

namespace Minimal.API.Tests.Products;

internal sealed class ProductStore : IProductRepository, IUnitOfWork
{
    public Product? Existing { get; init; }
    public int Reads { get; private set; }
    public CancellationToken ReadToken { get; private set; }
    public List<Product> Added { get; } = [];
    public int Saves { get; private set; }
    public CancellationToken SaveToken { get; private set; }
    public bool FailSave { get; init; }

    public void Add(Product product) => Added.Add(product);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
    {
        Saves++;
        SaveToken = cancellationToken;
        if (FailSave)
            throw new InvalidOperationException("Save failed.");

        if (Added.Count > 0)
            Added.Single().Id = 42;
        return Task.FromResult(1);
    }

    public Task<Product?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        Reads++;
        ReadToken = cancellationToken;
        return Task.FromResult(Existing?.Id == id ? Existing : null);
    }

    public GetProductsQuery? LastQuery { get; private set; }

    public Task<GetProductsResult.Success> GetProductsAsync(GetProductsQuery query, CancellationToken cancellationToken)
    {
        Reads++;
        ReadToken = cancellationToken;
        LastQuery = query;
        return Task.FromResult(new GetProductsResult.Success([], 0, query.Page, query.PageSize));
    }
}
