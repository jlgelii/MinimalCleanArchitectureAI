using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Minimal.Infrastructure;
using Xunit;

namespace Minimal.IntegrationTests.Products.Endpoints;

public class GetProductsEndpointTests : ProductIntegrationTestBase
{
    [Fact]
    public async Task GetProducts_ReturnsEmptyArrayWhenEmpty()
    {
        using var client = CreateClient();
        await using var scope = Factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<MinimalAIDbContext>();
        database.Products.RemoveRange(await database.Products.ToListAsync());
        await database.SaveChangesAsync();

        var products = await client.GetFromJsonAsync<JsonArray>("/api/product");

        Assert.Empty(products!);
    }

    [Theory]
    [InlineData("search=SAUV", "2")]
    [InlineData("search=perfUMES", "1,2")]
    [InlineData("category=%20perfume%20", "1,2")]
    [InlineData("category=perf", "")]
    [InlineData("search=diOR&category=Soap", "")]
    [InlineData("sortBy=name&sortDirection=desc", "1,4,2,3")]
    [InlineData("sortBy=category", "3,1,2,4")]
    [InlineData("sortBy=description&sortDirection=DESC", "1,2,3,4")]
    [InlineData("sortDirection=desc", "4,3,2,1")]
    [InlineData("pageSize=1&page=2&sortBy=category", "1")]
    [InlineData("pageSize=1&page=3&sortBy=category", "2")]
    public async Task GetProducts_FiltersAndOrdersBeforePaging(string query, string expectedIds)
    {
        using var client = CreateClient();

        var products = await client.GetFromJsonAsync<JsonArray>($"/api/product?{query}");

        Assert.Equal(expectedIds, string.Join(",", products!.Select(p => p!["id"]!.GetValue<int>())));
    }

    [Fact]
    public async Task GetProducts_CombinedQueryCountsOnlyActiveMatchesBeforePaging()
    {
        using var client = CreateClient();
        using var deletion = await client.DeleteAsync("/api/product/1");
        Assert.Equal(HttpStatusCode.NoContent, deletion.StatusCode);

        using var response = await client.GetAsync(
            "/api/product?search=perfumes&category=PERFUME&sortBy=name&sortDirection=asc&pageSize=1");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("1", Assert.Single(response.Headers.GetValues("X-Total-Count")));
        Assert.Equal("1", Assert.Single(response.Headers.GetValues("X-Page")));
        Assert.Equal("1", Assert.Single(response.Headers.GetValues("X-Page-Size")));
        Assert.Equal("1", Assert.Single(response.Headers.GetValues("X-Total-Pages")));
        var products = await response.Content.ReadFromJsonAsync<JsonArray>();
        Assert.Equal(2, Assert.Single(products!)!["id"]!.GetValue<int>());
    }

    [Fact]
    public async Task GetProducts_PagePastEndReturnsEmptyArrayAndTotalPagesRoundedUp()
    {
        using var client = CreateClient();

        using var response = await client.GetAsync("/api/product?page=3&pageSize=3");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("4", Assert.Single(response.Headers.GetValues("X-Total-Count")));
        Assert.Equal("2", Assert.Single(response.Headers.GetValues("X-Total-Pages")));
        Assert.Equal("3", Assert.Single(response.Headers.GetValues("X-Page")));
        Assert.Empty((await response.Content.ReadFromJsonAsync<JsonArray>())!);
    }

    [Fact]
    public async Task GetProducts_InvalidQueryReturnsFieldErrors()
    {
        using var client = CreateClient();

        using var response = await client.GetAsync(
            "/api/product?page=0&pageSize=101&sortBy=price&sortDirection=up&search=%20&category=%20");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonObject>();
        var errors = problem!["errors"]!.AsObject();
        foreach (var field in new[] { "page", "pageSize", "sortBy", "sortDirection", "search", "category" })
            Assert.True(errors.ContainsKey(field), field);
    }

    [Fact]
    public async Task GetProducts_ReturnsOkWithJson()
    {
        using var client = CreateClient();

        using var response = await client.GetAsync("/api/product");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task GetProducts_PreservesProductOrderValuesAndPublicFields()
    {
        using var client = CreateClient();
        var expected = JsonNode.Parse("""
            [
              {"id":1,"name":"Valentino Uomo","description":"Perfumes"},
              {"id":2,"name":"Dior Sauvage","description":"Perfumes"},
              {"id":3,"name":"Clover","description":"Chips"},
              {"id":4,"name":"Safeguard","description":"Bar soap"}
            ]
            """);

        var actual = await client.GetFromJsonAsync<JsonNode>("/api/product");

        Assert.True(JsonNode.DeepEquals(expected, actual), $"Unexpected response: {actual}");
    }
}
