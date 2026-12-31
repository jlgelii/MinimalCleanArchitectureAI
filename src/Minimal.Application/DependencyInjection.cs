using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Minimal.Application.Common.Behaviors;

namespace Minimal.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;
        foreach (var match in AssemblyScanner.FindValidatorsInAssembly(assembly, includeInternalTypes: true))
            services.AddScoped(match.InterfaceType, match.ValidatorType);

        return services.AddMediatR(options =>
        {
            options.RegisterServicesFromAssembly(assembly);
            options.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });
    }
}
