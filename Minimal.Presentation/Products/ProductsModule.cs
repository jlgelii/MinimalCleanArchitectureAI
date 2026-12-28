using Carter;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Minimal.Application.Products.Queries.GetProducts;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Minimal.Presentation.Products
{
    //public class ProductsModule : ICarterModule
    //{
    //    public void AddRoutes(IEndpointRouteBuilder app)
    //    {
    //        app.MapGet("api/product", async (ISender sender) =>
    //        {
    //            var result = await sender.Send(new GetProductsQuery());
    //            return Results.Ok(result);
    //        })
    //        .WithName("Get Product list");
    //    }
    //}
}
