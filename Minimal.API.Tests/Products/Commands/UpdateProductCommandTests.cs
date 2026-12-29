using Minimal.Application.Products.Command.UpdateProduct;
using Minimal.Domain.Entities;
using Xunit;

namespace Minimal.API.Tests.Products.Commands;

public class UpdateProductCommandTests
{
    private static ProductStore SeededStore() => new()
    {
        Existing = new Product { Id = 7, Name = "Old", Description = "Original", Category = "Food", CreatedBy = 9 }
    };

    [Fact]
    public async Task ValidUpdate_ChangesTrackedProductAndSavesOnce()
    {
        var store = SeededStore();
        var handler = new UpdateProductCommandHandler(store, store);
        using var source = new CancellationTokenSource();

        var result = await handler.Handle(new(7, " Tea ", " Green tea ", " Drinks "), source.Token);

        Assert.IsType<UpdateProductResult.Updated>(result);
        Assert.Equal("Tea", store.Existing!.Name);
        Assert.Equal("Green tea", store.Existing.Description);
        Assert.Equal("Drinks", store.Existing.Category);
        Assert.Equal(9, store.Existing.CreatedBy);
        Assert.Equal(1, store.Reads);
        Assert.Equal(1, store.Saves);
        Assert.Empty(store.Added);
        Assert.Equal(source.Token, store.ReadToken);
        Assert.Equal(source.Token, store.SaveToken);
    }

    [Theory]
    [InlineData(0, "Tea", "Green tea", "Drinks", "id")]
    [InlineData(-1, "Tea", "Green tea", "Drinks", "id")]
    [InlineData(7, null, "Green tea", "Drinks", "name")]
    [InlineData(7, "Tea", "  ", "Drinks", "description")]
    [InlineData(7, "Tea", "Green tea", "", "category")]
    public async Task InvalidCommand_RejectsBeforeLookup(int id, string? name, string description, string category, string field)
    {
        var store = SeededStore();
        var handler = new UpdateProductCommandHandler(store, store);

        var result = await handler.Handle(new(id, name, description, category), CancellationToken.None);

        var invalid = Assert.IsType<UpdateProductResult.Invalid>(result);
        Assert.Equal(field, Assert.Single(invalid.Errors).Key);
        Assert.Equal(0, store.Reads);
        Assert.Equal(0, store.Saves);
    }

    [Fact]
    public async Task MissingProduct_DoesNotInsertOrSave()
    {
        var store = SeededStore();
        var handler = new UpdateProductCommandHandler(store, store);

        var result = await handler.Handle(new(8, "Tea", "Green tea", "Drinks"), CancellationToken.None);

        Assert.IsType<UpdateProductResult.NotFound>(result);
        Assert.Empty(store.Added);
        Assert.Equal(0, store.Saves);
    }

    [Fact]
    public async Task CancelledUpdate_DoesNotReadOrSave()
    {
        var store = SeededStore();
        var handler = new UpdateProductCommandHandler(store, store);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            handler.Handle(new(7, "Tea", "Green tea", "Drinks"), new CancellationToken(true)));

        Assert.Equal(0, store.Reads);
        Assert.Equal(0, store.Saves);
    }

    [Fact]
    public async Task SaveFailure_PropagatesWithoutRetrying()
    {
        var store = new ProductStore { Existing = SeededStore().Existing, FailSave = true };
        var handler = new UpdateProductCommandHandler(store, store);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(new(7, "Tea", "Green tea", "Drinks"), CancellationToken.None));

        Assert.Equal(1, store.Saves);
    }
}
