using MediatR;

namespace Minimal.Application.Products.Queries.GetProductById;

public sealed record GetProductByIdQuery(int Id) : IRequest<GetProductByIdResult>;

public abstract record GetProductByIdResult
{
    public sealed record Found(int Id, string Name, string Description, string Category) : GetProductByIdResult;
    public sealed record NotFound : GetProductByIdResult;
    public sealed record Invalid(Dictionary<string, string[]> Errors) : GetProductByIdResult;
}
