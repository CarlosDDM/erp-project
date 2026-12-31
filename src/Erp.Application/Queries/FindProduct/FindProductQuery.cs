using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Queries.FindProduct;

public sealed record FindProductQuery(int Id, int? CompanyId = null) : IRequest<Result<ProductResponse>>;
