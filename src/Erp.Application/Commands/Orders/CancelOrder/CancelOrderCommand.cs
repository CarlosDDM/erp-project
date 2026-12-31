using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Orders.CancelOrder;

public sealed record CancelOrderCommand(int OrderId, int UserId, string Reason) : IRequest<Result<OrderResponse>>;
