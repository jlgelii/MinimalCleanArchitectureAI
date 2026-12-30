using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Minimal.Infrastructure;
using Xunit;

namespace Minimal.IntegrationTests.Products.Endpoints;

public class CreateProductEndpointTests : ProductIntegrationTestBase
{
    [Fact]
    public async Task PostProduct_CreatesProductAndIgnoresClientSuppliedServerFields()
    {
        using var client = CreateClient();
        var request = new { name = " Tea ", description = "Green tea", category = "Drinks", id = 1, createdBy = 99, isDeleted = true };

        using var response = await client.PostAsJsonAsync("/api/product", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<JsonObject>();
        var id = created!["id"]!.GetValue<int>();
        Assert.True(id > 4);
        Assert.Equal("Tea", created["name"]!.GetValue<string>());
        Assert.Equal("Green tea", created["description"]!.GetValue<string>());
        Assert.Equal("Drinks", created["category"]!.GetValue<string>());
        Assert.Equal(4, created.Count);

        await using var scope = Factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<MinimalAIDbContext>();
        var saved = await database.Products.SingleAsync(p => p.Id == id);
        Assert.Equal("Drinks", saved.Category);
        Assert.Equal(0, saved.CreatedBy);
        Assert.False(saved.IsDeleted);

        var products = await client.GetFromJsonAsync<JsonArray>("/api/product");
        Assert.Contains(products!, p => p!["id"]!.GetValue<int>() == id && p["name"]!.GetValue<string>() == "Tea");
    }

    [Fact]
    public async Task PostProduct_InvalidRequestReturnsAllErrorsAndLeavesProductsUnchanged()
    {
        using var client = CreateClient();

        using var response = await client.PostAsJsonAsync("/api/product", new { name = " ", category = (string?)null });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonObject>();
        var errors = problem!["errors"]!.AsObject();
        Assert.True(errors.ContainsKey("name"));
        Assert.True(errors.ContainsKey("description"));
        Assert.True(errors.ContainsKey("category"));
        Assert.Equal("Name is required.", errors["name"]![0]!.GetValue<string>());
        Assert.Equal("Description is required.", errors["description"]![0]!.GetValue<string>());
        Assert.Equal("Category is required.", errors["category"]![0]!.GetValue<string>());
        var products = await client.GetFromJsonAsync<JsonArray>("/api/product");
        Assert.Equal(4, products!.Count);
    }

    [Fact]
    public async Task PostProduct_LocationResolvesToCreatedProduct()
    {
        using var client = CreateClient();
        var request = new { name = "Tea", description = "Green tea", category = "Drinks" };

        using var response = await client.PostAsJsonAsync("/api/product", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        var created = await response.Content.ReadFromJsonAsync<JsonObject>();
        var fetched = await client.GetFromJsonAsync<JsonObject>(response.Headers.Location);
        Assert.True(JsonNode.DeepEquals(created, fetched));
    }
}
