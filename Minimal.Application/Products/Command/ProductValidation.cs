namespace Minimal.Application.Products.Command;

internal static class ProductValidation
{
    public static Dictionary<string, string[]> Validate(string? name, string? description, string? category)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(name))
            errors["name"] = ["Name is required."];
        if (string.IsNullOrWhiteSpace(description))
            errors["description"] = ["Description is required."];
        if (string.IsNullOrWhiteSpace(category))
            errors["category"] = ["Category is required."];

        return errors;
    }
}
