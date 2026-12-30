using Minimal.Application.Products.Queries.GetProducts;
using Minimal.Domain.Entities;

namespace Minimal.Application.Common.Interfaces.Persistence;

public interface IProductRepository
{
    void Add(Product product);
    Task<GetProductsResult.Success> GetProductsAsync(GetProductsQuery query, CancellationToken cancellationToken);
    Task<Product?> GetByIdAsync(int id, CancellationToken cancellationToken);
}
