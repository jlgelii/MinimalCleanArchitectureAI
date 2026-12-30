using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Minimal.Infrastructure;
using Xunit;

namespace Minimal.IntegrationTests.Products.Endpoints;

public class UpdateProductEndpointTests : ProductIntegrationTestBase
{
    [Fact]
    public async Task PutProduct_RepeatedUpdateChangesOnlyEditableFieldsOfRouteProduct()
    {
        using var client = CreateClient();
        var request = new { id = 2, name = " Tea ", description = "Green tea", category = "Drinks", createdBy = 99, isDeleted = true };

        using var first = await client.PutAsJsonAsync("/api/product/1", request);
        using var repeat = await client.PutAsJsonAsync("/api/product/1", request);

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, repeat.StatusCode);
        await using var scope = Factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<MinimalAIDbContext>();
        var products = await database.Products.OrderBy(p => p.Id).ToListAsync();
        Assert.Equal(4, products.Count);
        Assert.Equal("Tea", products[0].Name);
        Assert.Equal("Green tea", products[0].Description);
        Assert.Equal("Drinks", products[0].Category);
        Assert.Equal(0, products[0].CreatedBy);
        Assert.False(products[0].IsDeleted);
        Assert.Equal("Dior Sauvage", products[1].Name);
    }

    [Fact]
    public async Task PutProduct_InvalidFieldsReturnErrorsWithoutChangingProduct()
    {
        using var client = CreateClient();

        using var response = await client.PutAsJsonAsync("/api/product/1", new { name = "Changed", category = " " });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonObject>();
        var errors = problem!["errors"]!.AsObject();
        Assert.True(errors.ContainsKey("description"));
        Assert.True(errors.ContainsKey("category"));
        var products = await client.GetFromJsonAsync<JsonArray>("/api/product");
        Assert.Equal("Valentino Uomo", products![0]!["name"]!.GetValue<string>());
    }

    [Theory]
    [InlineData(0, HttpStatusCode.BadRequest)]
    [InlineData(999, HttpStatusCode.NotFound)]
    public async Task PutProduct_InvalidOrMissingIdDoesNotCreateProduct(int id, HttpStatusCode expected)
    {
        using var client = CreateClient();
        var request = new { name = "Tea", description = "Green tea", category = "Drinks" };

        using var response = await client.PutAsJsonAsync($"/api/product/{id}", request);

        Assert.Equal(expected, response.StatusCode);
        var products = await client.GetFromJsonAsync<JsonArray>("/api/product");
        Assert.Equal(4, products!.Count);
    }
}
