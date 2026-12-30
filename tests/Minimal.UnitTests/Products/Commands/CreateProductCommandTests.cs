using Minimal.Domain.Entities;
using Minimal.Application.Common.Exceptions;
using Minimal.Application.Products.Commands.CreateProduct;
using Moq;
using Xunit;

namespace Minimal.UnitTests.Products.Commands;

public class CreateProductCommandTests
{
    [Fact]
    public async Task ValidCommand_SavesOnceAndReturnsGeneratedId()
    {
        var store = new ProductStore();
        using var source = new CancellationTokenSource();
        Product? added = null;
        store.Repository.Setup(x => x.Add(It.IsAny<Product>())).Callback<Product>(product => added = product);
        store.UnitOfWork.Setup(x => x.SaveChangesAsync(source.Token))
            .Callback(() => added!.Id = 42).ReturnsAsync(1);
        var handler = new CreateProductCommandHandler(store.Repository.Object, store.UnitOfWork.Object);

        var result = await handler.Handle(new(" Tea ", " Green tea ", " Drinks "), source.Token);

        Assert.Equal(new CreateProductResult.Created(42, "Tea", "Green tea", "Drinks"), result);
        store.Repository.Verify(x => x.Add(It.IsAny<Product>()), Times.Once);
        store.UnitOfWork.Verify(x => x.SaveChangesAsync(source.Token), Times.Once);
        store.Repository.VerifyNoOtherCalls();
        store.UnitOfWork.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(null, "Green tea", "Drinks", "name")]
    [InlineData("Tea", "  ", "Drinks", "description")]
    [InlineData("Tea", "Green tea", "", "category")]
    public async Task MissingField_ReturnsErrorWithoutWriting(string? name, string description, string category, string field)
    {
        var store = new ProductStore();

        var invalid = await Assert.ThrowsAsync<RequestValidationException>(() =>
            store.SendAsync(new CreateProductCommand(name, description, category), CancellationToken.None));

        Assert.Equal(field, Assert.Single(invalid.Errors).Key);
        store.Repository.VerifyNoOtherCalls();
        store.UnitOfWork.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CancelledCommand_DoesNotStageOrSave()
    {
        var store = new ProductStore();
        var handler = new CreateProductCommandHandler(store.Repository.Object, store.UnitOfWork.Object);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            handler.Handle(new("Tea", "Green tea", "Drinks"), new CancellationToken(true)));
        store.Repository.VerifyNoOtherCalls();
        store.UnitOfWork.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SaveFailure_PropagatesWithoutRetrying()
    {
        var store = new ProductStore();
        store.Repository.Setup(x => x.Add(It.IsAny<Product>()));
        store.UnitOfWork.Setup(x => x.SaveChangesAsync(CancellationToken.None))
            .ThrowsAsync(new InvalidOperationException("Save failed."));
        var handler = new CreateProductCommandHandler(store.Repository.Object, store.UnitOfWork.Object);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(new("Tea", "Green tea", "Drinks"), CancellationToken.None));
        store.Repository.Verify(x => x.Add(It.IsAny<Product>()), Times.Once);
        store.UnitOfWork.Verify(x => x.SaveChangesAsync(CancellationToken.None), Times.Once);
        store.Repository.VerifyNoOtherCalls();
        store.UnitOfWork.VerifyNoOtherCalls();
    }
}
