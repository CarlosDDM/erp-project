using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Orders.RemoveOrderItem;

public sealed record RemoveOrderItemCommand(int OrderId, int ProductId, int? PackagingId = null) : IRequest<Result<OrderResponse>>;
