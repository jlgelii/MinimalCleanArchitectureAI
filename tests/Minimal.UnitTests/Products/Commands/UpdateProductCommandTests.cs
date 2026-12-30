using Minimal.Application.Common.Exceptions;
using Minimal.Application.Products.Commands.UpdateProduct;
using Minimal.Domain.Entities;
using Moq;
using Xunit;

namespace Minimal.UnitTests.Products.Commands;

public class UpdateProductCommandTests
{
    private static Product Sample() =>
        new(ProductFixture.Details("Old", "Original", "Food")) { Id = 7, CreatedBy = 9 };

    [Fact]
    public async Task ValidUpdate_ChangesTrackedProductAndSavesOnce()
    {
        var store = new ProductStore();
        using var source = new CancellationTokenSource();
        var product = Sample();
        store.Repository.Setup(x => x.GetByIdAsync(7, source.Token)).ReturnsAsync(product);
        store.UnitOfWork.Setup(x => x.SaveChangesAsync(source.Token))
            .ReturnsAsync(1);
        var handler = new UpdateProductCommandHandler(store.Repository.Object, store.UnitOfWork.Object);

        var result = await handler.Handle(new(7, " Tea ", " Green tea ", " Drinks "), source.Token);

        Assert.IsType<UpdateProductResult.Updated>(result);
        Assert.Equal("Tea", product.Name);
        Assert.Equal("Green tea", product.Description);
        Assert.Equal("Drinks", product.Category);
        Assert.Equal(9, product.CreatedBy);
        store.Repository.Verify(x => x.GetByIdAsync(7, source.Token), Times.Once);
        store.UnitOfWork.Verify(x => x.SaveChangesAsync(source.Token), Times.Once);
        store.Repository.VerifyNoOtherCalls();
        store.UnitOfWork.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(0, "Tea", "Green tea", "Drinks", "id")]
    [InlineData(-1, "Tea", "Green tea", "Drinks", "id")]
    [InlineData(7, null, "Green tea", "Drinks", "name")]
    [InlineData(7, "Tea", "  ", "Drinks", "description")]
    [InlineData(7, "Tea", "Green tea", "", "category")]
    public async Task InvalidCommand_RejectsBeforeLookup(int id, string? name, string description, string category, string field)
    {
        var store = new ProductStore();

        var invalid = await Assert.ThrowsAsync<RequestValidationException>(() =>
            store.SendAsync(new UpdateProductCommand(id, name, description, category), CancellationToken.None));

        Assert.Equal(field, Assert.Single(invalid.Errors).Key);
        store.Repository.VerifyNoOtherCalls();
        store.UnitOfWork.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task MissingProduct_DoesNotInsertOrSave()
    {
        var store = new ProductStore();
        store.Repository.Setup(x => x.GetByIdAsync(8, CancellationToken.None)).ReturnsAsync((Product?)null);
        var handler = new UpdateProductCommandHandler(store.Repository.Object, store.UnitOfWork.Object);

        var result = await handler.Handle(new(8, "Tea", "Green tea", "Drinks"), CancellationToken.None);

        Assert.IsType<UpdateProductResult.NotFound>(result);
        store.Repository.Verify(x => x.GetByIdAsync(8, CancellationToken.None), Times.Once);
        store.Repository.VerifyNoOtherCalls();
        store.UnitOfWork.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CancelledUpdate_DoesNotReadOrSave()
    {
        var store = new ProductStore();
        var handler = new UpdateProductCommandHandler(store.Repository.Object, store.UnitOfWork.Object);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            handler.Handle(new(7, "Tea", "Green tea", "Drinks"), new CancellationToken(true)));
        store.Repository.VerifyNoOtherCalls();
        store.UnitOfWork.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SaveFailure_PropagatesWithoutRetrying()
    {
        var store = new ProductStore();
        var product = Sample();
        store.Repository.Setup(x => x.GetByIdAsync(7, CancellationToken.None)).ReturnsAsync(product);
        store.UnitOfWork.Setup(x => x.SaveChangesAsync(CancellationToken.None))
            .ThrowsAsync(new InvalidOperationException("Save failed."));
        var handler = new UpdateProductCommandHandler(store.Repository.Object, store.UnitOfWork.Object);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(new(7, "Tea", "Green tea", "Drinks"), CancellationToken.None));
        store.Repository.Verify(x => x.GetByIdAsync(7, CancellationToken.None), Times.Once);
        store.UnitOfWork.Verify(x => x.SaveChangesAsync(CancellationToken.None), Times.Once);
        store.Repository.VerifyNoOtherCalls();
        store.UnitOfWork.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task InvalidIdAndDetails_ReturnAllErrorsBeforeLookup()
    {
        var store = new ProductStore();

        var invalid = await Assert.ThrowsAsync<RequestValidationException>(() =>
            store.SendAsync(new UpdateProductCommand(0, null, "", " "), CancellationToken.None));

        Assert.Equal(["category", "description", "id", "name"], invalid.Errors.Keys.Order());
        store.Repository.VerifyNoOtherCalls();
        store.UnitOfWork.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task DeletedProduct_ReturnsNotFoundWithoutSaving()
    {
        var store = new ProductStore();
        var product = Sample();
        product.Delete();
        store.Repository.Setup(x => x.GetByIdAsync(7, CancellationToken.None)).ReturnsAsync(product);
        var handler = new UpdateProductCommandHandler(store.Repository.Object, store.UnitOfWork.Object);

        var result = await handler.Handle(new(7, "Tea", "Green tea", "Drinks"), CancellationToken.None);

        Assert.IsType<UpdateProductResult.NotFound>(result);
        store.Repository.Verify(x => x.GetByIdAsync(7, CancellationToken.None), Times.Once);
        store.Repository.VerifyNoOtherCalls();
        store.UnitOfWork.VerifyNoOtherCalls();
    }
}
