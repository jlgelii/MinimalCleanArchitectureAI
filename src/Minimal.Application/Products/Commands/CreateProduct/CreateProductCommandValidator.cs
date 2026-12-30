using FluentValidation;

namespace Minimal.Application.Products.Commands.CreateProduct;

internal sealed class CreateProductCommandValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductCommandValidator()
    {
        RuleFor(x => x.Name).RequiredText();
        RuleFor(x => x.Description).RequiredText();
        RuleFor(x => x.Category).RequiredText();
    }
}
