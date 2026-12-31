using MediatR;
using Minimal.Application.Common.Interfaces.Persistence;
using Minimal.Domain.Entities;

namespace Minimal.Application.Products.Commands.UpdateProduct;

public sealed class UpdateProductCommandHandler(IProductRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateProductCommand, UpdateProductResult>
{
    public async Task<UpdateProductResult> Handle(UpdateProductCommand request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!ProductDetails.TryCreate(request.Name, request.Description, request.Category, out var details, out var errors))
            return new UpdateProductResult.Invalid(errors);

        var product = await repository.GetByIdAsync(request.Id, cancellationToken);
        if (product is null || product.IsDeleted)
            return new UpdateProductResult.NotFound();

        product.Update(details);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new UpdateProductResult.Updated();
    }
}
