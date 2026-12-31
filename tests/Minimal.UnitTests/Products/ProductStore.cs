using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Minimal.Application;
using Minimal.Application.Common.Interfaces.Persistence;
using Moq;

namespace Minimal.UnitTests.Products;

internal sealed class ProductStore
{
    public Mock<IProductRepository> Repository { get; } = new(MockBehavior.Strict);
    public Mock<IUnitOfWork> UnitOfWork { get; } = new(MockBehavior.Strict);

    public async Task<TResponse> SendAsync<TResponse>(IRequest<TResponse> request, CancellationToken token)
    {
        var services = new ServiceCollection();
        services.AddApplicationServices();
        services.AddSingleton(Repository.Object);
        services.AddSingleton(UnitOfWork.Object);
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(request, token);
    }
}
