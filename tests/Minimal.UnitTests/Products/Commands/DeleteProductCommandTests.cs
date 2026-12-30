using Minimal.Application.Common.Exceptions;
using Minimal.Application.Products.Commands.DeleteProduct;
using Minimal.Domain.Entities;
using Moq;
using Xunit;

namespace Minimal.UnitTests.Products.Commands;

public class DeleteProductCommandTests
{
    private static Product Sample() =>
        new(ProductFixture.Details("Tea", "Green tea", "Drinks")) { Id = 7, CreatedBy = 9 };

    [Fact]
    public async Task Delete_MarksTrackedProductAndSavesOnce()
    {
        var store = new ProductStore();
        using var source = new CancellationTokenSource();
        var product = Sample();
        store.Repository.Setup(x => x.GetByIdAsync(7, source.Token)).ReturnsAsync(product);
        store.UnitOfWork.Setup(x => x.SaveChangesAsync(source.Token))
            .ReturnsAsync(1);
        var handler = new DeleteProductCommandHandler(store.Repository.Object, store.UnitOfWork.Object);

        var result = await handler.Handle(new(7), source.Token);

        Assert.IsType<DeleteProductResult.Deleted>(result);
        Assert.True(product.IsDeleted);
        Assert.Equal(9, product.CreatedBy);
        store.Repository.Verify(x => x.GetByIdAsync(7, source.Token), Times.Once);
        store.UnitOfWork.Verify(x => x.SaveChangesAsync(source.Token), Times.Once);
        store.Repository.VerifyNoOtherCalls();
        store.UnitOfWork.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task InvalidId_RejectsBeforeLookup(int id)
    {
        var store = new ProductStore();

        var invalid = await Assert.ThrowsAsync<RequestValidationException>(() =>
            store.SendAsync(new DeleteProductCommand(id), CancellationToken.None));

        Assert.Equal("id", Assert.Single(invalid.Errors).Key);
        store.Repository.VerifyNoOtherCalls();
        store.UnitOfWork.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(7)]
    [InlineData(8)]
    public async Task DeletedOrMissingProduct_ReturnsNotFoundWithoutSaving(int id)
    {
        var store = new ProductStore();
        var product = Sample();
        product.Delete();
        store.Repository.Setup(x => x.GetByIdAsync(id, CancellationToken.None)).ReturnsAsync(id == product.Id ? product : null);
        var handler = new DeleteProductCommandHandler(store.Repository.Object, store.UnitOfWork.Object);

        var result = await handler.Handle(new(id), CancellationToken.None);

        Assert.IsType<DeleteProductResult.NotFound>(result);
        store.Repository.Verify(x => x.GetByIdAsync(id, CancellationToken.None), Times.Once);
        store.Repository.VerifyNoOtherCalls();
        store.UnitOfWork.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CancelledDelete_DoesNotReadOrSave()
    {
        var store = new ProductStore();
        var handler = new DeleteProductCommandHandler(store.Repository.Object, store.UnitOfWork.Object);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            handler.Handle(new(7), new CancellationToken(true)));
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
        var handler = new DeleteProductCommandHandler(store.Repository.Object, store.UnitOfWork.Object);

        await Assert.ThrowsAsync<InvalidOperationException>(() => handler.Handle(new(7), CancellationToken.None));
        store.Repository.Verify(x => x.GetByIdAsync(7, CancellationToken.None), Times.Once);
        store.UnitOfWork.Verify(x => x.SaveChangesAsync(CancellationToken.None), Times.Once);
        store.Repository.VerifyNoOtherCalls();
        store.UnitOfWork.VerifyNoOtherCalls();
    }
}
