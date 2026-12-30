using FluentValidation;

namespace Minimal.Application.Products;

internal static class ProductValidation
{
    public static void RequiredText<T>(this IRuleBuilderInitial<T, string?> rule) =>
        rule.NotEmpty().WithMessage("{PropertyName} is required.");

    public static void PositiveId<T>(this IRuleBuilderInitial<T, int> rule) =>
        rule.GreaterThan(0).WithMessage("Id must be positive.");
}
