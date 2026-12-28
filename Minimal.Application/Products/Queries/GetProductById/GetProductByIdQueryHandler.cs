using MediatR;
using Minimal.Application.Repositories;

namespace Minimal.Application.Products.Queries.GetProductById;

public sealed class GetProductByIdQueryHandler(IProductRepository repository)
    : IRequestHandler<GetProductByIdQuery, GetProductByIdResult>
{
    public async Task<GetProductByIdResult> Handle(GetProductByIdQuery request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (request.Id <= 0)
            return new GetProductByIdResult.Invalid(new() { ["id"] = ["Id must be positive."] });

        var product = await repository.GetByIdAsync(request.Id, cancellationToken);
        if (product is null || product.IsDeleted)
            return new GetProductByIdResult.NotFound();

        return new GetProductByIdResult.Found(product.Id, product.Name, product.Description, product.Category);
    }
}
