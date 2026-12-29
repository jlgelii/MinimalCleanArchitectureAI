using Minimal.Application.Products.Command.CreateProduct;
using Xunit;

namespace Minimal.API.Tests.Products.Commands;

public class CreateProductCommandTests
{
    [Fact]
    public async Task ValidCommand_SavesOnceAndReturnsGeneratedId()
    {
        var store = new ProductStore();
        var handler = new CreateProductCommandHandler(store, store);
        using var source = new CancellationTokenSource();

        var result = await handler.Handle(new(" Tea ", " Green tea ", " Drinks "), source.Token);

        Assert.Equal(new CreateProductResult.Created(42, "Tea", "Green tea", "Drinks"), result);
        Assert.Single(store.Added);
        Assert.Equal(1, store.Saves);
        Assert.Equal(source.Token, store.SaveToken);
    }

    [Theory]
    [InlineData(null, "Green tea", "Drinks", "name")]
    [InlineData("Tea", "  ", "Drinks", "description")]
    [InlineData("Tea", "Green tea", "", "category")]
    public async Task MissingField_ReturnsErrorWithoutWriting(string? name, string description, string category, string field)
    {
        var store = new ProductStore();
        var handler = new CreateProductCommandHandler(store, store);

        var result = await handler.Handle(new(name, description, category), CancellationToken.None);

        var invalid = Assert.IsType<CreateProductResult.Invalid>(result);
        Assert.Equal(field, Assert.Single(invalid.Errors).Key);
        Assert.Empty(store.Added);
        Assert.Equal(0, store.Saves);
    }

    [Fact]
    public async Task CancelledCommand_DoesNotStageOrSave()
    {
        var store = new ProductStore();
        var handler = new CreateProductCommandHandler(store, store);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            handler.Handle(new("Tea", "Green tea", "Drinks"), new CancellationToken(true)));

        Assert.Empty(store.Added);
        Assert.Equal(0, store.Saves);
    }

    [Fact]
    public async Task SaveFailure_PropagatesWithoutRetrying()
    {
        var store = new ProductStore { FailSave = true };
        var handler = new CreateProductCommandHandler(store, store);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(new("Tea", "Green tea", "Drinks"), CancellationToken.None));

        Assert.Equal(1, store.Saves);
    }
}
