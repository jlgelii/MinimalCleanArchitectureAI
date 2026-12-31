using MediatR;
using Minimal.Application.Common.Interfaces.Persistence;

namespace Minimal.Application.Products.Queries.GetProducts;

public sealed class GetProductsQueryHandler(IProductRepository repository)
    : IRequestHandler<GetProductsQuery, GetProductsResult>
{
    public async Task<GetProductsResult> Handle(GetProductsQuery request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var paged = request.Page.HasValue || request.PageSize.HasValue;
        var page = request.Page ?? 1;
        var pageSize = request.PageSize ?? 20;
        var sortBy = request.SortBy?.Trim().ToLowerInvariant() ?? "id";
        var direction = request.SortDirection?.Trim().ToLowerInvariant() ?? "asc";
        var search = request.Search?.Trim();
        var category = request.Category?.Trim();

        var query = new GetProductsQuery(paged ? page : null, paged ? pageSize : null,
            search, category, sortBy, direction);
        return await repository.GetProductsAsync(query, cancellationToken);
    }
}
