using MediatR;
using Minimal.Application.Common.Interfaces.Persistence;

namespace Minimal.Application.Products.Queries.GetProductById;

public sealed class GetProductByIdQueryHandler(IProductRepository repository)
    : IRequestHandler<GetProductByIdQuery, GetProductByIdResult>
{
    public async Task<GetProductByIdResult> Handle(GetProductByIdQuery request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var product = await repository.GetByIdAsync(request.Id, cancellationToken);
        if (product is null || product.IsDeleted)
            return new GetProductByIdResult.NotFound();

        return new GetProductByIdResult.Found(product.Id, product.Name, product.Description, product.Category);
    }
}
