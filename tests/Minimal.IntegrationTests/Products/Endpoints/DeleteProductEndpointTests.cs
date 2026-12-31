using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Minimal.Infrastructure;
using Xunit;

namespace Minimal.IntegrationTests.Products.Endpoints;

public class DeleteProductEndpointTests : ProductIntegrationTestBase
{
    [Fact]
    public async Task DeleteProduct_RetainsRowButHidesItFromReadsAndFurtherWrites()
    {
        using var client = CreateClient();

        using var response = await client.DeleteAsync("/api/product/1");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var products = await client.GetFromJsonAsync<JsonArray>("/api/product");
        Assert.Equal(new[] { 2, 3, 4 }, products!.Select(p => p!["id"]!.GetValue<int>()));

        using var repeat = await client.DeleteAsync("/api/product/1");
        Assert.Equal(HttpStatusCode.NotFound, repeat.StatusCode);
        var request = new { name = "Changed", description = "Updated", category = "Other" };
        using var update = await client.PutAsJsonAsync("/api/product/1", request);
        Assert.Equal(HttpStatusCode.NotFound, update.StatusCode);

        await using var scope = Factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<MinimalAIDbContext>();
        var deleted = await database.Products.IgnoreQueryFilters().SingleAsync(p => p.Id == 1);
        Assert.True(deleted.IsDeleted);
        Assert.Equal("Valentino Uomo", deleted.Name);
        Assert.Equal("Perfumes", deleted.Description);
        Assert.Equal("Perfume", deleted.Category);
    }

    [Theory]
    [InlineData(0, HttpStatusCode.BadRequest)]
    [InlineData(-1, HttpStatusCode.BadRequest)]
    [InlineData(999, HttpStatusCode.NotFound)]
    public async Task DeleteProduct_InvalidOrMissingIdLeavesProductsUnchanged(int id, HttpStatusCode expected)
    {
        using var client = CreateClient();

        using var response = await client.DeleteAsync($"/api/product/{id}");

        Assert.Equal(expected, response.StatusCode);
        if (expected == HttpStatusCode.BadRequest)
        {
            var problem = await response.Content.ReadFromJsonAsync<JsonObject>();
            Assert.NotNull(problem!["errors"]!["id"]);
        }

        var products = await client.GetFromJsonAsync<JsonArray>("/api/product");
        Assert.Equal(4, products!.Count);
    }
}
