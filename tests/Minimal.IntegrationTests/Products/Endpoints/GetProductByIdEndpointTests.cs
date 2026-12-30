using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Xunit;

namespace Minimal.IntegrationTests.Products.Endpoints;

public class GetProductByIdEndpointTests : ProductIntegrationTestBase
{
    [Fact]
    public async Task GetProductById_ReturnsOnlyPublicDetailsOfRequestedProduct()
    {
        using var client = CreateClient();
        var expected = JsonNode.Parse("""
            {"id":3,"name":"Clover","description":"Chips","category":"Chips"}
            """);

        using var response = await client.GetAsync("/api/product/3");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var actual = await response.Content.ReadFromJsonAsync<JsonObject>();
        Assert.True(JsonNode.DeepEquals(expected, actual), $"Unexpected response: {actual}");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task GetProductById_NonPositiveIdReturnsValidationProblem(int id)
    {
        using var client = CreateClient();

        using var response = await client.GetAsync($"/api/product/{id}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonObject>();
        Assert.NotNull(problem!["errors"]!["id"]);
    }

    [Fact]
    public async Task GetProductById_SoftDeletedAndMissingProductsReturnSameNotFoundResponse()
    {
        using var client = CreateClient();
        using var deletion = await client.DeleteAsync("/api/product/1");
        Assert.Equal(HttpStatusCode.NoContent, deletion.StatusCode);

        using var deleted = await client.GetAsync("/api/product/1");
        using var missing = await client.GetAsync("/api/product/999");

        Assert.Equal(HttpStatusCode.NotFound, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal(await missing.Content.ReadAsStringAsync(), await deleted.Content.ReadAsStringAsync());
    }
}
