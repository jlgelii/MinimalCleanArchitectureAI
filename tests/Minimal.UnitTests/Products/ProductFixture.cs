using Minimal.Domain.Entities;
using Xunit;

namespace Minimal.UnitTests.Products;

internal static class ProductFixture
{
    public static ProductDetails Details(string name, string description, string category)
    {
        Assert.True(ProductDetails.TryCreate(name, description, category, out var details, out _));
        return details;
    }
}
