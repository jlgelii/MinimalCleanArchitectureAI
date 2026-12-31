using FluentValidation;

namespace Minimal.Application.Products.Queries.GetProducts;

internal sealed class GetProductsQueryValidator : AbstractValidator<GetProductsQuery>
{
    public GetProductsQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThan(0).WithMessage("Page must be positive.")
            .Must((query, page) => ((long)(page ?? 1) - 1) * (query.PageSize ?? 20) <= int.MaxValue)
            .WithMessage("Page offset is too large.")
            .When(x => x.PageSize is null or (>= 1 and <= 100), ApplyConditionTo.CurrentValidator);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100)
            .WithMessage("Page size must be between 1 and 100.");
        RuleFor(x => x.SortBy).Must(value => value?.Trim().ToLowerInvariant() is null or "id" or "name" or "description" or "category")
            .WithMessage("Sort by id, name, description, or category.");
        RuleFor(x => x.SortDirection).Must(value => value?.Trim().ToLowerInvariant() is null or "asc" or "desc")
            .WithMessage("Sort direction must be asc or desc.");
        RuleFor(x => x.Search).NotEmpty().When(x => x.Search is not null)
            .WithMessage("Search must not be blank.");
        RuleFor(x => x.Category).NotEmpty().When(x => x.Category is not null)
            .WithMessage("Category must not be blank.");
    }
}
