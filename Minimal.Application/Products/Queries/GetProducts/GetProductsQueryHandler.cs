using MediatR;
using Minimal.Application.Repositories;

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
        var errors = new Dictionary<string, string[]>();

        if (page < 1)
            errors["page"] = ["Page must be positive."];
        if (pageSize is < 1 or > 100)
            errors["pageSize"] = ["Page size must be between 1 and 100."];
        else if (((long)page - 1) * pageSize > int.MaxValue)
            errors["page"] = ["Page offset is too large."];
        if (sortBy is not ("id" or "name" or "description" or "category"))
            errors["sortBy"] = ["Sort by id, name, description, or category."];
        if (direction is not ("asc" or "desc"))
            errors["sortDirection"] = ["Sort direction must be asc or desc."];

        var search = request.Search?.Trim();
        var category = request.Category?.Trim();
        if (search is { Length: 0 })
            errors["search"] = ["Search must not be blank."];
        if (category is { Length: 0 })
            errors["category"] = ["Category must not be blank."];

        if (errors.Count > 0)
            return new GetProductsResult.Invalid(errors);

        var query = new GetProductsQuery(paged ? page : null, paged ? pageSize : null,
            search, category, sortBy, direction);
        return await repository.GetProductsAsync(query, cancellationToken);
    }
}
