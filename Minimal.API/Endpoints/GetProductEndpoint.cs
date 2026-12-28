using Carter;
using MediatR;
using Minimal.Application.Products.Queries.GetProducts;

namespace Minimal.API.Endpoints
{
    public  class ProductEndpoint : ICarterModule
    {
        public void AddRoutes(IEndpointRouteBuilder app)
        {
            app.MapGet("api/product", async (ISender sender) =>
            {
                var result = await sender.Send(new GetProductsQuery());
                return Results.Ok(result);
            })
            .WithName("Get Product list");
        }
    }
}
