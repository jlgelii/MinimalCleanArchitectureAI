
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Minimal.Application.Products.Queries.GetProducts
{
    public record GetProductsQuery() : IRequest<List<GetProductsQueryResponse>>;
    
}
