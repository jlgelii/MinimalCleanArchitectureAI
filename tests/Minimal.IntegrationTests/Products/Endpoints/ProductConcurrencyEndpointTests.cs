using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Minimal.Application.Common.Interfaces.Persistence;
using Minimal.Infrastructure;
using Xunit;

namespace Minimal.IntegrationTests.Products.Endpoints;

public class ProductConcurrencyEndpointTests : ProductIntegrationTestBase
{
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
        await using var conflicting = Factory.WithWebHostBuilder(builder =>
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
}
