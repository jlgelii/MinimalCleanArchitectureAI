using MediatR;

namespace Minimal.Application.Products.Commands.DeleteProduct;

public sealed record DeleteProductCommand(int Id) : IRequest<DeleteProductResult>;

public abstract record DeleteProductResult
{
    public sealed record Deleted : DeleteProductResult;
    public sealed record NotFound : DeleteProductResult;
    public sealed record Invalid(Dictionary<string, string[]> Errors) : DeleteProductResult;
}
