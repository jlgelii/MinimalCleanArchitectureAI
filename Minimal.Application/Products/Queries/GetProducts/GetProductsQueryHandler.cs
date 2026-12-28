using MediatR;
using Minimal.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Minimal.Application.Products.Queries.GetProducts
{
    public class GetProductsQueryHandler : IRequestHandler<GetProductsQuery, List<GetProductsQueryResponse>>
    {
        private List<Product> products = new List<Product>()
        {
            new Product { Id = 1, Name = "Valentino Uomo", Description = "Perfumes", Category = "Perfume" },
            new Product { Id = 2, Name = "Dior Sauvage", Description = "Perfumes", Category = "Perfume" },
            new Product { Id = 3, Name = "Clover", Description = "Chips", Category = "Chips" },
            new Product { Id = 4, Name = "Safeguard", Description = "Bar soap", Category = "Soap" },
        };


        public async Task<List<GetProductsQueryResponse>> Handle(GetProductsQuery request, CancellationToken cancellationToken)
        {
            return await Task.FromResult(products.Select(p => new GetProductsQueryResponse
            {
                Id = p.Id,
                Name = p.Name,
                Description = p.Description,
            })
            .ToList());
        }
    }
}
