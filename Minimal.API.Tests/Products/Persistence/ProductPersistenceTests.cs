using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Minimal.Application.Persistence;
using Minimal.Application.Repositories;
using Xunit;

namespace Minimal.API.Tests.Products.Persistence;

public class ProductPersistenceTests : ProductIntegrationTestBase
{
    [Fact]
    public async Task GetProducts_ReflectsRepositoryChangesOnlyAfterUnitOfWorkSaves()
    {
        using var client = CreateClient();
        await using var scope = Factory.Services.CreateAsyncScope();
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
        await using var scope = Factory.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IProductRepository>();

        var product = await repository.GetByIdAsync(-1, CancellationToken.None);

        Assert.Null(product);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task StaleWrite_CannotChangeProductAfterConcurrentDelete(bool deleteAgain)
    {
        using var client = CreateClient();
        await using var scope = Factory.Services.CreateAsyncScope();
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
}
