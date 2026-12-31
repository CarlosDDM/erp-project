using MediatR;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Orders.CreateOrder;

public sealed record CreateOrderCommand(int CompanyId, int UserId, List<OrderItemRequest>? Items = null) : IRequest<Result<OrderResponse>>;
