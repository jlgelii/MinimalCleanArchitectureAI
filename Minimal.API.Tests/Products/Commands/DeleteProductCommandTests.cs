using Minimal.Application.Products.Command.DeleteProduct;
using Minimal.Domain.Entities;
using Xunit;

namespace Minimal.API.Tests.Products.Commands;

public class DeleteProductCommandTests
{
    private static Product Sample() => new()
    {
        Id = 7, Name = "Tea", Description = "Green tea", Category = "Drinks", CreatedBy = 9
    };

    [Fact]
    public async Task Delete_MarksTrackedProductAndSavesOnce()
    {
        var product = Sample();
        var store = new ProductStore { Existing = product };
        var handler = new DeleteProductCommandHandler(store, store);
        using var source = new CancellationTokenSource();

        var result = await handler.Handle(new(7), source.Token);

        Assert.IsType<DeleteProductResult.Deleted>(result);
        Assert.True(product.IsDeleted);
        Assert.Equal(9, product.CreatedBy);
        Assert.Equal(1, store.Reads);
        Assert.Equal(1, store.Saves);
        Assert.Equal(source.Token, store.ReadToken);
        Assert.Equal(source.Token, store.SaveToken);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task InvalidId_RejectsBeforeLookup(int id)
    {
        var store = new ProductStore();
        var handler = new DeleteProductCommandHandler(store, store);

        var result = await handler.Handle(new(id), CancellationToken.None);

        var invalid = Assert.IsType<DeleteProductResult.Invalid>(result);
        Assert.Equal("id", Assert.Single(invalid.Errors).Key);
        Assert.Equal(0, store.Reads);
        Assert.Equal(0, store.Saves);
    }

    [Theory]
    [InlineData(7)]
    [InlineData(8)]
    public async Task DeletedOrMissingProduct_ReturnsNotFoundWithoutSaving(int id)
    {
        var product = Sample();
        product.IsDeleted = true;
        var store = new ProductStore { Existing = product };
        var handler = new DeleteProductCommandHandler(store, store);

        var result = await handler.Handle(new(id), CancellationToken.None);

        Assert.IsType<DeleteProductResult.NotFound>(result);
        Assert.Equal(0, store.Saves);
    }

    [Fact]
    public async Task CancelledDelete_DoesNotReadOrSave()
    {
        var store = new ProductStore { Existing = Sample() };
        var handler = new DeleteProductCommandHandler(store, store);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            handler.Handle(new(7), new CancellationToken(true)));

        Assert.Equal(0, store.Reads);
        Assert.Equal(0, store.Saves);
    }

    [Fact]
    public async Task SaveFailure_PropagatesWithoutRetrying()
    {
        var store = new ProductStore { Existing = Sample(), FailSave = true };
        var handler = new DeleteProductCommandHandler(store, store);

        await Assert.ThrowsAsync<InvalidOperationException>(() => handler.Handle(new(7), CancellationToken.None));

        Assert.Equal(1, store.Saves);
    }
}
