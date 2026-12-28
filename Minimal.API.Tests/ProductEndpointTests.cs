using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace Minimal.API.Tests;

public class ProductEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private HttpClient CreateClient() => factory.CreateClient(new()
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false
    });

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
