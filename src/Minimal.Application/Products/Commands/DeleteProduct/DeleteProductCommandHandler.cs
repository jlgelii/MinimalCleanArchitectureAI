using MediatR;
using Minimal.Application.Common.Interfaces.Persistence;

namespace Minimal.Application.Products.Commands.DeleteProduct;

public sealed class DeleteProductCommandHandler(IProductRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteProductCommand, DeleteProductResult>
{
    public async Task<DeleteProductResult> Handle(DeleteProductCommand request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var product = await repository.GetByIdAsync(request.Id, cancellationToken);
        if (product is null || product.IsDeleted)
            return new DeleteProductResult.NotFound();

        product.Delete();
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new DeleteProductResult.Deleted();
    }
}
