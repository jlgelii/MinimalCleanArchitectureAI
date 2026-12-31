using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Minimal.Infrastructure;
using Xunit;

namespace Minimal.IntegrationTests.Products;

public abstract class ProductIntegrationTestBase : IAsyncLifetime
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

    protected WebApplicationFactory<Program> Factory { get; } = new TestFactory();

    public async Task InitializeAsync()
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<MinimalAIDbContext>();
        Assert.True(database.Database.IsInMemory());
        await database.Database.EnsureCreatedAsync();
    }

    public Task DisposeAsync() => Factory.DisposeAsync().AsTask();

    protected HttpClient CreateClient() => Factory.CreateClient(new()
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false
    });
}
