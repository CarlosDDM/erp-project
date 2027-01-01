using MediatR;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Orders.CheckoutOrder;

public sealed record CheckoutOrderCommand(int OrderId, List<OrderPaymentRequest> Payments,
    decimal? ExpectedTotal = null) : IRequest<Result<OrderResponse>>;
