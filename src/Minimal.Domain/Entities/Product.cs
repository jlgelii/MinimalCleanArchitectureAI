using System.Diagnostics.CodeAnalysis;
using Minimal.Domain.Common;

namespace Minimal.Domain.Entities;

public sealed class Product : BaseEntities
{
    // EF Core materializes the persisted scalar values.
    private Product(string name, string description, string category)
    {
        Name = name;
        Description = description;
        Category = category;
    }

    public Product(ProductDetails details) => Update(details);

    public int Id { get; internal set; }
    public string Name { get; private set; }
    public string Description { get; private set; }
    public string Category { get; private set; }

    [MemberNotNull(nameof(Name), nameof(Description), nameof(Category))]
    public void Update(ProductDetails details)
    {
        ArgumentNullException.ThrowIfNull(details);
        if (IsDeleted)
            throw new InvalidOperationException("A deleted product cannot be updated.");

        Name = details.Name;
        Description = details.Description;
        Category = details.Category;
    }

    public void Delete() => IsDeleted = true;
}
