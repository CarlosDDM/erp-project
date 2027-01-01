using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Orders.UpdateOrderItem;

public sealed record UpdateOrderItemCommand(int OrderId, int ProductId, decimal Quantity, decimal Discount,
    int? PackagingId = null) : IRequest<Result<OrderResponse>>;
