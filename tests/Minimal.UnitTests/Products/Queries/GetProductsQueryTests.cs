using Minimal.Application.Common.Exceptions;
using Minimal.Application.Products.Queries.GetProducts;
using Moq;
using Xunit;

namespace Minimal.UnitTests.Products.Queries;

public class GetProductsQueryTests
{
    [Fact]
    public async Task NoOptions_PreservesUnpagedIdOrderAndForwardsCancellation()
    {
        var store = new ProductStore();
        using var source = new CancellationTokenSource();
        var expected = new GetProductsQuery(SortBy: "id", SortDirection: "asc");
        store.Repository.Setup(x => x.GetProductsAsync(expected, source.Token))
            .ReturnsAsync(new GetProductsResult.Success([], 0, expected.Page, expected.PageSize));
        var handler = new GetProductsQueryHandler(store.Repository.Object);

        var result = await handler.Handle(new(), source.Token);

        Assert.IsType<GetProductsResult.Success>(result);
        store.Repository.Verify(x => x.GetProductsAsync(expected, source.Token), Times.Once);
        store.Repository.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(2, null, 2, 20)]
    [InlineData(null, 100, 1, 100)]
    [InlineData(1, 1, 1, 1)]
    public async Task NormalizesOptionsAndDefaultsMissingPagingValues(int? page, int? size, int expectedPage, int expectedSize)
    {
        var store = new ProductStore();
        var expected = new GetProductsQuery(expectedPage, expectedSize, "Tea", "Drinks", "name", "desc");
        store.Repository.Setup(x => x.GetProductsAsync(expected, CancellationToken.None))
            .ReturnsAsync(new GetProductsResult.Success([], 0, expected.Page, expected.PageSize));
        var handler = new GetProductsQueryHandler(store.Repository.Object);

        await handler.Handle(new(page, size, " Tea ", " Drinks ", " Name ", " DESC "), CancellationToken.None);
        store.Repository.Verify(x => x.GetProductsAsync(expected, CancellationToken.None), Times.Once);
        store.Repository.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(0, 1, "page")]
    [InlineData(-1, 1, "page")]
    [InlineData(1, 0, "pageSize")]
    [InlineData(1, -1, "pageSize")]
    [InlineData(1, 101, "pageSize")]
    [InlineData(int.MaxValue, 2, "page")]
    public async Task InvalidPaging_DoesNotRead(int page, int size, string field)
    {
        var store = new ProductStore();

        var invalid = await Assert.ThrowsAsync<RequestValidationException>(() =>
            store.SendAsync(new GetProductsQuery(page, size), CancellationToken.None));

        Assert.Equal(field, Assert.Single(invalid.Errors).Key);
        store.Repository.VerifyNoOtherCalls();
        store.UnitOfWork.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task InvalidFiltersAndSort_ReturnAllErrorsWithoutReading()
    {
        var store = new ProductStore();

        var invalid = await Assert.ThrowsAsync<RequestValidationException>(() =>
            store.SendAsync(new GetProductsQuery(Search: " ", Category: "", SortBy: "createdBy", SortDirection: "up"),
            CancellationToken.None));

        Assert.Equal(new[] { "category", "search", "sortBy", "sortDirection" }, invalid.Errors.Keys.Order());
        store.Repository.VerifyNoOtherCalls();
        store.UnitOfWork.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CancelledRequest_DoesNotRead()
    {
        var store = new ProductStore();
        var handler = new GetProductsQueryHandler(store.Repository.Object);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            handler.Handle(new(), new CancellationToken(true)));
        store.Repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task InvalidPageSize_DoesNotReportSpuriousOffsetOverflow()
    {
        var store = new ProductStore();

        var invalid = await Assert.ThrowsAsync<RequestValidationException>(() =>
            store.SendAsync(new GetProductsQuery(int.MaxValue, 101), CancellationToken.None));

        Assert.Equal("Page size must be between 1 and 100.", Assert.Single(Assert.Single(invalid.Errors).Value));
        store.Repository.VerifyNoOtherCalls();
        store.UnitOfWork.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task DefaultPageSize_RejectsOverflowBeforeLookup()
    {
        var store = new ProductStore();

        var invalid = await Assert.ThrowsAsync<RequestValidationException>(() =>
            store.SendAsync(new GetProductsQuery(Page: int.MaxValue), CancellationToken.None));

        Assert.Equal("Page offset is too large.", Assert.Single(invalid.Errors["page"]));
        store.Repository.VerifyNoOtherCalls();
        store.UnitOfWork.VerifyNoOtherCalls();
    }
}
