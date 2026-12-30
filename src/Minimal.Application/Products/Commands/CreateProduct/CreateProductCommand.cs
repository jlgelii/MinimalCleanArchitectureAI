using MediatR;

namespace Minimal.Application.Products.Commands.CreateProduct;

public sealed record CreateProductCommand(string? Name, string? Description, string? Category)
    : IRequest<CreateProductResult>;

public abstract record CreateProductResult
{
    public sealed record Created(int Id, string Name, string Description, string Category) : CreateProductResult;
    public sealed record Invalid(Dictionary<string, string[]> Errors) : CreateProductResult;
}
