using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Minimal.Application.Persistence;
using Minimal.Application.Repositories;
using Minimal.Infrastructure;
using Xunit;

namespace Minimal.API.Tests;

public class ProductEndpointTests : IAsyncLifetime
{
    private sealed class TestFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            var databaseName = Guid.NewGuid().ToString("N");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IDbContextOptionsConfiguration<MinimalAIDbContext>>();
                services.AddDbContext<MinimalAIDbContext>(options =>
                    options.UseInMemoryDatabase(databaseName));
            });
        }
    }

    private readonly TestFactory factory = new();

    public async Task InitializeAsync()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<MinimalAIDbContext>();
        Assert.True(database.Database.IsInMemory());
        await database.Database.EnsureCreatedAsync();
    }

    public Task DisposeAsync() => factory.DisposeAsync().AsTask();

    [Fact]
    public async Task GetProducts_ReflectsRepositoryChangesOnlyAfterUnitOfWorkSaves()
    {
        using var client = CreateClient();
        await using var scope = factory.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IProductRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var product = await repository.GetByIdAsync(1, CancellationToken.None);
        Assert.NotNull(product);
        product.Name = "Updated";

        var before = await client.GetFromJsonAsync<JsonArray>("/api/product");
        Assert.Equal("Valentino Uomo", before![0]!["name"]!.GetValue<string>());

        var saved = await unitOfWork.SaveChangesAsync();
        var after = await client.GetFromJsonAsync<JsonArray>("/api/product");

        Assert.Equal(1, saved);
        Assert.Equal("Updated", after![0]!["name"]!.GetValue<string>());
    }

    [Fact]
    public async Task GetById_ReturnsNullWhenProductIsMissing()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IProductRepository>();

        var product = await repository.GetByIdAsync(-1, CancellationToken.None);

        Assert.Null(product);
    }

    [Fact]
    public async Task GetProducts_ReturnsEmptyArrayWhenEmpty()
    {
        using var client = CreateClient();
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<MinimalAIDbContext>();
        database.Products.RemoveRange(await database.Products.ToListAsync());
        await database.SaveChangesAsync();

        var products = await client.GetFromJsonAsync<JsonArray>("/api/product");

        Assert.Empty(products!);
    }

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

        await using var scope = factory.Services.CreateAsyncScope();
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
        var products = await client.GetFromJsonAsync<JsonArray>("/api/product");
        Assert.Equal(4, products!.Count);
    }

    [Fact]
    public async Task PutProduct_RepeatedUpdateChangesOnlyEditableFieldsOfRouteProduct()
    {
        using var client = CreateClient();
        var request = new { id = 2, name = " Tea ", description = "Green tea", category = "Drinks", createdBy = 99, isDeleted = true };

        using var first = await client.PutAsJsonAsync("/api/product/1", request);
        using var repeat = await client.PutAsJsonAsync("/api/product/1", request);

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, repeat.StatusCode);
        await using var scope = factory.Services.CreateAsyncScope();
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

        await using var scope = factory.Services.CreateAsyncScope();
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

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task StaleWrite_CannotChangeProductAfterConcurrentDelete(bool deleteAgain)
    {
        using var client = CreateClient();
        await using var scope = factory.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IProductRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var product = await repository.GetByIdAsync(1, CancellationToken.None);
        Assert.NotNull(product);

        using var deletion = await client.DeleteAsync("/api/product/1");
        Assert.Equal(HttpStatusCode.NoContent, deletion.StatusCode);
        if (deleteAgain)
            product.IsDeleted = true;
        else
            product.Name = "Stale update";

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => unitOfWork.SaveChangesAsync());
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

    private sealed class ConflictingUnitOfWork : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
            => throw new DbUpdateConcurrencyException();
    }

    [Theory]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    public async Task ConcurrentWrite_ReturnsConflict(string method)
    {
        await using var conflicting = factory.WithWebHostBuilder(builder =>
            builder.ConfigureServices(services => services.AddScoped<IUnitOfWork, ConflictingUnitOfWork>()));
        using var client = conflicting.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        await using var scope = conflicting.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<MinimalAIDbContext>();
        Assert.True(database.Database.IsInMemory());
        await database.Database.EnsureCreatedAsync();

        using var response = method == "PUT"
            ? await client.PutAsJsonAsync("/api/product/1", new { name = "Tea", description = "Green tea", category = "Drinks" })
            : await client.DeleteAsync("/api/product/1");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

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
