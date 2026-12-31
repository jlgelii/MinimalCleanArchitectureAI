using MediatR;

namespace Minimal.Application.Products.Commands.UpdateProduct;

public sealed record UpdateProductCommand(int Id, string? Name, string? Description, string? Category)
    : IRequest<UpdateProductResult>;

public abstract record UpdateProductResult
{
    public sealed record Updated : UpdateProductResult;
    public sealed record NotFound : UpdateProductResult;
    public sealed record Invalid(Dictionary<string, string[]> Errors) : UpdateProductResult;
}
