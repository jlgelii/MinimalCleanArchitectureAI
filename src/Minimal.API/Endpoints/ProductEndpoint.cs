using Carter;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Minimal.Application.Products.Commands.DeleteProduct;
using Minimal.Application.Products.Commands.UpdateProduct;
using Minimal.Application.Products.Commands.CreateProduct;
using Minimal.Application.Products.Queries.GetProductById;
using Minimal.Application.Products.Queries.GetProducts;

namespace Minimal.API.Endpoints
{
    public sealed record UpdateProductRequest(string? Name, string? Description, string? Category);

    public class ProductEndpoint : ICarterModule
    {
        private static async ValueTask<object?> HandleWriteConflict(
            EndpointFilterInvocationContext context, EndpointFilterDelegate next)
        {
            try
            {
                return await next(context);
            }
            catch (DbUpdateConcurrencyException)
            {
                return Results.Conflict();
            }
        }

        public void AddRoutes(IEndpointRouteBuilder app)
        {
            app.MapPost("api/product", async (CreateProductCommand command, ISender sender, CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(command, cancellationToken);
                return result switch
                {
                    CreateProductResult.Created created => Results.CreatedAtRoute("GetProductById", new { id = created.Id }, created),
                    CreateProductResult.Invalid invalid => Results.ValidationProblem(invalid.Errors),
                    _ => throw new InvalidOperationException("Unexpected product creation result.")
                };
            })
            .WithName("CreateProduct")
            .Produces<CreateProductResult.Created>(StatusCodes.Status201Created)
            .ProducesValidationProblem();

            app.MapPut("api/product/{id:int}", async (int id, UpdateProductRequest request,
                ISender sender, CancellationToken cancellationToken) =>
            {
                var command = new UpdateProductCommand(id, request.Name, request.Description, request.Category);
                var result = await sender.Send(command, cancellationToken);
                return result switch
                {
                    UpdateProductResult.Updated => Results.NoContent(),
                    UpdateProductResult.NotFound => Results.NotFound(),
                    UpdateProductResult.Invalid invalid => Results.ValidationProblem(invalid.Errors),
                    _ => throw new InvalidOperationException("Unexpected product update result.")
                };
            })
            .WithName("UpdateProduct")
            .AddEndpointFilter(HandleWriteConflict)
            .Produces(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .ProducesValidationProblem();

            app.MapDelete("api/product/{id:int}", async (int id, ISender sender, CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(new DeleteProductCommand(id), cancellationToken);
                return result switch
                {
                    DeleteProductResult.Deleted => Results.NoContent(),
                    DeleteProductResult.NotFound => Results.NotFound(),
                    DeleteProductResult.Invalid invalid => Results.ValidationProblem(invalid.Errors),
                    _ => throw new InvalidOperationException("Unexpected product deletion result.")
                };
            })
            .WithName("DeleteProduct")
            .AddEndpointFilter(HandleWriteConflict)
            .Produces(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .ProducesValidationProblem();

            app.MapGet("api/product/{id:int}", async (int id, ISender sender, CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(new GetProductByIdQuery(id), cancellationToken);
                return result switch
                {
                    GetProductByIdResult.Found product => Results.Ok(product),
                    GetProductByIdResult.NotFound => Results.NotFound(),
                    GetProductByIdResult.Invalid invalid => Results.ValidationProblem(invalid.Errors),
                    _ => throw new InvalidOperationException("Unexpected product lookup result.")
                };
            })
            .WithName("GetProductById")
            .Produces<GetProductByIdResult.Found>()
            .Produces(StatusCodes.Status404NotFound)
            .ProducesValidationProblem();

            app.MapGet("api/product", async ([AsParameters] GetProductsQuery query, HttpResponse response,
                ISender sender, CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(query, cancellationToken);
                if (result is GetProductsResult.Invalid invalid)
                    return Results.ValidationProblem(invalid.Errors);

                var products = (GetProductsResult.Success)result;
                response.Headers["X-Total-Count"] = products.TotalCount.ToString();
                if (products.Page is int page && products.PageSize is int size)
                {
                    response.Headers["X-Page"] = page.ToString();
                    response.Headers["X-Page-Size"] = size.ToString();
                    response.Headers["X-Total-Pages"] = Math.Ceiling((double)products.TotalCount / size).ToString();
                }

                return Results.Ok(products.Items);
            })
            .WithName("Get Product list")
            .Produces<List<GetProductsQueryResponse>>()
            .ProducesValidationProblem();
        }
    }
}
