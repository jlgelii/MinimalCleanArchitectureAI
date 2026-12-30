using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Minimal.Application;
using Minimal.Application.Common.Exceptions;
using Moq;
using Xunit;

namespace Minimal.UnitTests;

public class ValidationBehaviorTests
{
    public sealed record Echo(string Text) : IRequest<string>;

    [Fact]
    public async Task PlainStringResponse_ValidatesBeforeDispatch()
    {
        var validator = new InlineValidator<Echo>();
        validator.RuleFor(x => x.Text).NotEmpty().WithMessage("Text is required.");
        var services = new ServiceCollection();
        services.AddApplicationServices();
        services.AddSingleton<IValidator<Echo>>(validator);
        var handler = new Mock<IRequestHandler<Echo, string>>(MockBehavior.Strict);
        var valid = new Echo("Hello");
        handler.Setup(x => x.Handle(valid, CancellationToken.None)).ReturnsAsync(valid.Text);
        services.AddSingleton(handler.Object);
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        var invalid = await Assert.ThrowsAsync<RequestValidationException>(() => sender.Send(new Echo(" ")));

        Assert.Equal("Text is required.", Assert.Single(invalid.Errors["text"]));
        handler.VerifyNoOtherCalls();
        Assert.Equal("Hello", await sender.Send(valid));
        handler.Verify(x => x.Handle(valid, CancellationToken.None), Times.Once);
    }
}
