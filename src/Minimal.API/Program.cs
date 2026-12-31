using Carter;
using Microsoft.EntityFrameworkCore;
using Minimal.Application.Common.Interfaces.Persistence;
using Minimal.Infrastructure;
using Minimal.Infrastructure.Repositories;
using Minimal.Application;
using Minimal.Application.Common.Exceptions;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddApplicationServices();
builder.Services.AddCarter();
builder.Services.AddDbContext<MinimalAIDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("MinimalAI")
        ?? throw new InvalidOperationException("Configure ConnectionStrings:MinimalAI.")));
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IUnitOfWork>(services => services.GetRequiredService<MinimalAIDbContext>());

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.Use(async (context, next) =>
{
    try
    {
        await next(context);
    }
    catch (RequestValidationException exception) when (!context.Response.HasStarted)
    {
        await Results.ValidationProblem(exception.Errors).ExecuteAsync(context);
    }
});

app.MapCarter();


app.Run();

public partial class Program { }
