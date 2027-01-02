using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Queries.Counting.SearchCountingProducts;

public sealed record SearchCountingProductsQuery(string Search) : IRequest<Result<List<CountingProductResponse>>>;
