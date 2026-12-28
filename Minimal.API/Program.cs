using Carter;
using Microsoft.EntityFrameworkCore;
using Minimal.Application.Persistence;
using Minimal.Application.Repositories;
using Minimal.Infrastructure;
using Minimal.Infrastructure.Repositories;
using Minimal.Application;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddMediatR(x => x.RegisterServicesFromAssembly(typeof(EntryPoint).Assembly));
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

app.MapCarter();


app.Run();

public partial class Program { }
