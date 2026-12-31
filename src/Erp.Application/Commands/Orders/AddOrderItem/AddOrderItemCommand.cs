using MediatR;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Orders.AddOrderItem;

public sealed record AddOrderItemCommand(int OrderId, OrderItemRequest Item) : IRequest<Result<OrderResponse>>;
