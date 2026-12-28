using MediatR;

namespace Minimal.Application.Products.Queries.GetProducts;

public sealed record GetProductsQuery(
    int? Page = null,
    int? PageSize = null,
    string? Search = null,
    string? Category = null,
    string? SortBy = null,
    string? SortDirection = null) : IRequest<GetProductsResult>;

public abstract record GetProductsResult
{
    public sealed record Success(List<GetProductsQueryResponse> Items, int TotalCount, int? Page, int? PageSize)
        : GetProductsResult;

    public sealed record Invalid(Dictionary<string, string[]> Errors) : GetProductsResult;
}
