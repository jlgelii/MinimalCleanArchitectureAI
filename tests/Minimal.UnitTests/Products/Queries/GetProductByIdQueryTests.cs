using Minimal.Application.Common.Exceptions;
using Minimal.Application.Products.Queries.GetProductById;
using Minimal.Domain.Entities;
using Moq;
using Xunit;

namespace Minimal.UnitTests.Products.Queries;

public class GetProductByIdQueryTests
{
    private static Product Sample() =>
        new(ProductFixture.Details("Tea", "Green tea", "Drinks")) { Id = 7, CreatedBy = 9 };

    [Fact]
    public async Task ActiveProduct_ReturnsDetailsWithOneRead()
    {
        var store = new ProductStore();
        using var source = new CancellationTokenSource();
        var product = Sample();
        store.Repository.Setup(x => x.GetByIdAsync(7, source.Token)).ReturnsAsync(product);
        var handler = new GetProductByIdQueryHandler(store.Repository.Object);

        var result = await handler.Handle(new(7), source.Token);

        Assert.Equal(new GetProductByIdResult.Found(7, "Tea", "Green tea", "Drinks"), result);
        store.Repository.Verify(x => x.GetByIdAsync(7, source.Token), Times.Once);
        store.Repository.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task InvalidId_ReturnsValidationErrorBeforeLookup(int id)
    {
        var store = new ProductStore();

        var invalid = await Assert.ThrowsAsync<RequestValidationException>(() =>
            store.SendAsync(new GetProductByIdQuery(id), CancellationToken.None));

        Assert.Equal("id", Assert.Single(invalid.Errors).Key);
        store.Repository.VerifyNoOtherCalls();
        store.UnitOfWork.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(7)]
    [InlineData(8)]
    public async Task DeletedOrMissingProduct_ReturnsNotFound(int id)
    {
        var store = new ProductStore();
        var product = Sample();
        product.Delete();
        store.Repository.Setup(x => x.GetByIdAsync(id, CancellationToken.None)).ReturnsAsync(id == product.Id ? product : null);
        var handler = new GetProductByIdQueryHandler(store.Repository.Object);

        var result = await handler.Handle(new(id), CancellationToken.None);

        Assert.IsType<GetProductByIdResult.NotFound>(result);
        store.Repository.Verify(x => x.GetByIdAsync(id, CancellationToken.None), Times.Once);
        store.Repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CancelledQuery_SkipsLookup()
    {
        var store = new ProductStore();
        var handler = new GetProductByIdQueryHandler(store.Repository.Object);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            handler.Handle(new(7), new CancellationToken(true)));
        store.Repository.VerifyNoOtherCalls();
    }
}
