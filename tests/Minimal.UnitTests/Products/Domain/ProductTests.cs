using Minimal.Domain.Entities;
using Xunit;

namespace Minimal.UnitTests.Products.Domain;

public class ProductTests
{
    [Fact]
    public void Details_NormalizeBeforeValueComparison()
    {
        var details = ProductFixture.Details(" Tea ", " Green tea ", " Drinks ");

        Assert.Equal(ProductFixture.Details("Tea", "Green tea", "Drinks"), details);
    }

    [Fact]
    public void InvalidDetails_ReportEveryMissingField()
    {
        var valid = ProductDetails.TryCreate(null, " ", "", out var details, out var errors);

        Assert.False(valid);
        Assert.Null(details);
        Assert.Equal(["category", "description", "name"], errors.Keys.Order());
    }

    [Fact]
    public void DeletedProduct_RejectsChangesAndPreservesDetails()
    {
        var product = new Product(ProductFixture.Details("Tea", "Green tea", "Drinks"));
        product.Delete();

        Assert.Throws<InvalidOperationException>(() =>
            product.Update(ProductFixture.Details("Apple", "Red apple", "Fruit")));

        Assert.True(product.IsDeleted);
        Assert.Equal("Tea", product.Name);
        Assert.Equal("Green tea", product.Description);
        Assert.Equal("Drinks", product.Category);
    }
}
