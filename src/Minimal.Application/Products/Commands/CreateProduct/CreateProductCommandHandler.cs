using MediatR;
using Minimal.Application.Common.Interfaces.Persistence;
using Minimal.Domain.Entities;

namespace Minimal.Application.Products.Commands.CreateProduct;

public sealed class CreateProductCommandHandler(IProductRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<CreateProductCommand, CreateProductResult>
{
    public async Task<CreateProductResult> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!ProductDetails.TryCreate(request.Name, request.Description, request.Category, out var details, out var errors))
            return new CreateProductResult.Invalid(errors);

        var product = new Product(details);

        repository.Add(product);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new CreateProductResult.Created(product.Id, product.Name, product.Description, product.Category);
    }
}
