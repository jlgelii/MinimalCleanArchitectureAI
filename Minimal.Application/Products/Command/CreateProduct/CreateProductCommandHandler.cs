using MediatR;
using Minimal.Application.Persistence;
using Minimal.Application.Repositories;
using Minimal.Domain.Entities;

namespace Minimal.Application.Products.Command.CreateProduct;

public sealed class CreateProductCommandHandler(IProductRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<CreateProductCommand, CreateProductResult>
{
    public async Task<CreateProductResult> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var errors = ProductValidation.Validate(request.Name, request.Description, request.Category);
        if (errors.Count > 0)
            return new CreateProductResult.Invalid(errors);

        var product = new Product
        {
            Name = request.Name!.Trim(),
            Description = request.Description!.Trim(),
            Category = request.Category!.Trim()
        };

        repository.Add(product);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new CreateProductResult.Created(product.Id, product.Name, product.Description, product.Category);
    }
}
