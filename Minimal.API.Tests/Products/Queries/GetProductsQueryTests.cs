using Minimal.Application.Products.Queries.GetProducts;
using Xunit;

namespace Minimal.API.Tests.Products.Queries;

public class GetProductsQueryTests
{
    [Fact]
    public async Task NoOptions_PreservesUnpagedIdOrderAndForwardsCancellation()
    {
        var store = new ProductStore();
        var handler = new GetProductsQueryHandler(store);
        using var source = new CancellationTokenSource();

        var result = await handler.Handle(new(), source.Token);

        Assert.IsType<GetProductsResult.Success>(result);
        Assert.Equal(new GetProductsQuery(SortBy: "id", SortDirection: "asc"), store.LastQuery);
        Assert.Equal(source.Token, store.ReadToken);
        Assert.Equal(1, store.Reads);
    }

    [Theory]
    [InlineData(2, null, 2, 20)]
    [InlineData(null, 100, 1, 100)]
    [InlineData(1, 1, 1, 1)]
    public async Task NormalizesOptionsAndDefaultsMissingPagingValues(int? page, int? size, int expectedPage, int expectedSize)
    {
        var store = new ProductStore();
        var handler = new GetProductsQueryHandler(store);

        await handler.Handle(new(page, size, " Tea ", " Drinks ", " Name ", " DESC "), CancellationToken.None);

        Assert.Equal(new GetProductsQuery(expectedPage, expectedSize, "Tea", "Drinks", "name", "desc"), store.LastQuery);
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
        var handler = new GetProductsQueryHandler(store);

        var result = await handler.Handle(new(page, size), CancellationToken.None);

        var invalid = Assert.IsType<GetProductsResult.Invalid>(result);
        Assert.Equal(field, Assert.Single(invalid.Errors).Key);
        Assert.Equal(0, store.Reads);
    }

    [Fact]
    public async Task InvalidFiltersAndSort_ReturnAllErrorsWithoutReading()
    {
        var store = new ProductStore();
        var handler = new GetProductsQueryHandler(store);

        var result = await handler.Handle(new(Search: " ", Category: "", SortBy: "createdBy", SortDirection: "up"),
            CancellationToken.None);

        var invalid = Assert.IsType<GetProductsResult.Invalid>(result);
        Assert.Equal(new[] { "category", "search", "sortBy", "sortDirection" }, invalid.Errors.Keys.Order());
        Assert.Equal(0, store.Reads);
    }

    [Fact]
    public async Task CancelledRequest_DoesNotRead()
    {
        var store = new ProductStore();
        var handler = new GetProductsQueryHandler(store);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            handler.Handle(new(), new CancellationToken(true)));

        Assert.Equal(0, store.Reads);
    }
}
