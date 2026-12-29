using MediatR;
using Minimal.Application.Persistence;
using Minimal.Application.Repositories;

namespace Minimal.Application.Products.Command.UpdateProduct;

public sealed class UpdateProductCommandHandler(IProductRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateProductCommand, UpdateProductResult>
{
    public async Task<UpdateProductResult> Handle(UpdateProductCommand request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var errors = ProductValidation.Validate(request.Name, request.Description, request.Category);
        if (request.Id <= 0)
            errors["id"] = ["Id must be positive."];
        if (errors.Count > 0)
            return new UpdateProductResult.Invalid(errors);

        var product = await repository.GetByIdAsync(request.Id, cancellationToken);
        if (product is null)
            return new UpdateProductResult.NotFound();

        product.Name = request.Name!.Trim();
        product.Description = request.Description!.Trim();
        product.Category = request.Category!.Trim();

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new UpdateProductResult.Updated();
    }
}
