using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Queries.Orders.FindOrder;

public sealed record FindOrderQuery(int Id) : IRequest<Result<OrderResponse>>;
