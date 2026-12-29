using MediatR;
using Minimal.Application.Persistence;
using Minimal.Application.Repositories;

namespace Minimal.Application.Products.Command.DeleteProduct;

public sealed class DeleteProductCommandHandler(IProductRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteProductCommand, DeleteProductResult>
{
    public async Task<DeleteProductResult> Handle(DeleteProductCommand request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (request.Id <= 0)
            return new DeleteProductResult.Invalid(new() { ["id"] = ["Id must be positive."] });

        var product = await repository.GetByIdAsync(request.Id, cancellationToken);
        if (product is null || product.IsDeleted)
            return new DeleteProductResult.NotFound();

        product.IsDeleted = true;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new DeleteProductResult.Deleted();
    }
}
