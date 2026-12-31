using FluentValidation;

namespace Minimal.Application.Products.Commands.UpdateProduct;

internal sealed class UpdateProductCommandValidator : AbstractValidator<UpdateProductCommand>
{
    public UpdateProductCommandValidator()
    {
        RuleFor(x => x.Id).PositiveId();
        RuleFor(x => x.Name).RequiredText();
        RuleFor(x => x.Description).RequiredText();
        RuleFor(x => x.Category).RequiredText();
    }
}
