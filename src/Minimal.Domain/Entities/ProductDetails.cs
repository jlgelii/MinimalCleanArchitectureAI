using System.Diagnostics.CodeAnalysis;

namespace Minimal.Domain.Entities;

public sealed record ProductDetails
{
    public string Name { get; }
    public string Description { get; }
    public string Category { get; }

    private ProductDetails(string name, string description, string category)
    {
        Name = name;
        Description = description;
        Category = category;
    }

    public static bool TryCreate(string? name, string? description, string? category,
        [NotNullWhen(true)] out ProductDetails? details, out Dictionary<string, string[]> errors)
    {
        errors = new();
        if (string.IsNullOrWhiteSpace(name))
            errors["name"] = ["Name is required."];
        if (string.IsNullOrWhiteSpace(description))
            errors["description"] = ["Description is required."];
        if (string.IsNullOrWhiteSpace(category))
            errors["category"] = ["Category is required."];

        if (errors.Count > 0)
        {
            details = null;
            return false;
        }

        details = new ProductDetails(name!.Trim(), description!.Trim(), category!.Trim());
        return true;
    }
}
