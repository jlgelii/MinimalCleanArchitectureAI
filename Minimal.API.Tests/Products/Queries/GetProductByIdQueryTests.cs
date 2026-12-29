using Minimal.Application.Products.Queries.GetProductById;
using Minimal.Domain.Entities;
using Xunit;

namespace Minimal.API.Tests.Products.Queries;

public class GetProductByIdQueryTests
{
    private static Product Sample() => new()
    {
        Id = 7, Name = "Tea", Description = "Green tea", Category = "Drinks", CreatedBy = 9
    };

    [Fact]
    public async Task ActiveProduct_ReturnsDetailsWithOneRead()
    {
        var store = new ProductStore { Existing = Sample() };
        var handler = new GetProductByIdQueryHandler(store);
        using var source = new CancellationTokenSource();

        var result = await handler.Handle(new(7), source.Token);

        Assert.Equal(new GetProductByIdResult.Found(7, "Tea", "Green tea", "Drinks"), result);
        Assert.Equal(1, store.Reads);
        Assert.Equal(source.Token, store.ReadToken);
        Assert.Equal(0, store.Saves);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task InvalidId_ReturnsValidationErrorBeforeLookup(int id)
    {
        var store = new ProductStore();
        var handler = new GetProductByIdQueryHandler(store);

        var result = await handler.Handle(new(id), CancellationToken.None);

        var invalid = Assert.IsType<GetProductByIdResult.Invalid>(result);
        Assert.Equal("id", Assert.Single(invalid.Errors).Key);
        Assert.Equal(0, store.Reads);
    }

    [Theory]
    [InlineData(7)]
    [InlineData(8)]
    public async Task DeletedOrMissingProduct_ReturnsNotFound(int id)
    {
        var product = Sample();
        product.IsDeleted = true;
        var handler = new GetProductByIdQueryHandler(new ProductStore { Existing = product });

        var result = await handler.Handle(new(id), CancellationToken.None);

        Assert.IsType<GetProductByIdResult.NotFound>(result);
    }

    [Fact]
    public async Task CancelledQuery_SkipsLookup()
    {
        var store = new ProductStore();
        var handler = new GetProductByIdQueryHandler(store);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            handler.Handle(new(7), new CancellationToken(true)));

        Assert.Equal(0, store.Reads);
    }
}
